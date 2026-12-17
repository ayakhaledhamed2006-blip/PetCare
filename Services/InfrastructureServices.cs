using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.SignalR;
using MimeKit;
using PetCare.Hubs;

namespace PetCare.Services;

public class SettingsService : ISettingsService
{
    private readonly ApplicationDbContext _db;
    public SettingsService(ApplicationDbContext db) => _db = db;

    public async Task<string> GetAsync(string key)
    {
        var value = await _db.SystemSettings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).FirstOrDefaultAsync();
        return value ?? (SettingKeys.Defaults.TryGetValue(key, out var d) ? d : "");
    }

    public async Task<int> GetIntAsync(string key, int fallback) =>
        int.TryParse(await GetAsync(key), out var v) ? v : fallback;

    public async Task<bool> GetBoolAsync(string key, bool fallback) =>
        bool.TryParse(await GetAsync(key), out var v) ? v : fallback;

    public async Task<Dictionary<string, string>> GetAllAsync()
    {
        var stored = await _db.SystemSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
        foreach (var (k, v) in SettingKeys.Defaults) stored.TryAdd(k, v);
        return stored;
    }

    public async Task SetAsync(string key, string value)
    {
        var setting = await _db.SystemSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (setting == null) _db.SystemSettings.Add(new SystemSetting { Key = key, Value = value });
        else { setting.Value = value; setting.UpdatedAtUtc = DateTime.UtcNow; }
        await _db.SaveChangesAsync();
    }
}

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;
    public AuditService(ApplicationDbContext db) => _db = db;

    public async Task LogAsync(string? userId, string action, string? entityType = null, string? entityId = null, string? details = null)
    {
        string? name = null;
        if (userId != null)
            name = await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync();
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId, UserName = name, Action = action, EntityType = entityType, EntityId = entityId,
            Details = details != null && details.Length > 500 ? details[..500] : details
        });
        await _db.SaveChangesAsync();
    }
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, IWebHostEnvironment env, ILogger<EmailService> logger)
    { _config = config; _env = env; _logger = logger; }

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        var enabled = _config.GetValue<bool>("Email:Enabled");
        var host = _config["Email:Host"];
        if (!enabled || string.IsNullOrWhiteSpace(host))
        {
            // Development fallback: write the email to App_Data/emails so it can be opened in a browser.
            var dir = Path.Combine(_env.ContentRootPath, "App_Data", "emails");
            Directory.CreateDirectory(dir);
            var safe = string.Concat(to.Select(c => char.IsLetterOrDigit(c) ? c : '_'));
            var path = Path.Combine(dir, $"{DateTime.UtcNow:yyyyMMddHHmmss}-{safe}.html");
            await File.WriteAllTextAsync(path, $"<h3>{System.Net.WebUtility.HtmlEncode(subject)}</h3>{htmlBody}");
            _logger.LogInformation("Email disabled. Message to {To} saved to {Path}", to, path);
            return;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_config["Email:FromName"] ?? "PetCare", _config["Email:FromAddress"] ?? "no-reply@petcare.local"));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = htmlBody };

            using var client = new SmtpClient();
            await client.ConnectAsync(host, _config.GetValue("Email:Port", 587), SecureSocketOptions.StartTlsWhenAvailable);
            var user = _config["Email:UserName"];
            if (!string.IsNullOrEmpty(user))
                await client.AuthenticateAsync(user, _config["Email:Password"]);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send email to {To}", to);
        }
    }
}

public class LocalFileStorage : IFileStorage
{
    private static readonly string[] ImageExt = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private static readonly string[] DocExt = { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".pdf" };
    private readonly string _root;
    private readonly ISettingsService _settings;

    public LocalFileStorage(IWebHostEnvironment env, IConfiguration config, ISettingsService settings)
    {
        _settings = settings;
        var configured = config["Storage:RootPath"] ?? "App_Data/uploads";
        _root = Path.GetFullPath(Path.IsPathRooted(configured) ? configured : Path.Combine(env.ContentRootPath, configured));
        Directory.CreateDirectory(_root);
    }

    public async Task<ServiceResult<StoredFile>> SaveAsync(IFormFile file, string category, UploadKind kind)
    {
        if (file == null || file.Length == 0) return ServiceResult<StoredFile>.Fail("The file is empty.");
        var maxMb = await _settings.GetIntAsync(SettingKeys.MaxUploadMb, 5);
        if (file.Length > maxMb * 1024L * 1024L)
            return ServiceResult<StoredFile>.Fail($"\"{file.FileName}\" is larger than {maxMb} MB.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = kind == UploadKind.Image ? ImageExt : DocExt;
        if (!allowed.Contains(ext))
            return ServiceResult<StoredFile>.Fail($"\"{file.FileName}\" is not allowed. Use {string.Join(", ", allowed)}.");

        // Verify the real content (magic bytes), not only the extension.
        var header = new byte[12];
        await using (var peek = file.OpenReadStream())
        {
            var read = await peek.ReadAsync(header.AsMemory(0, header.Length));
            if (read < 4 || !SignatureMatches(ext, header))
                return ServiceResult<StoredFile>.Fail($"\"{file.FileName}\" does not look like a valid {ext} file.");
        }

        var safeCategory = new string(category.Where(char.IsLetterOrDigit).ToArray());
        var relative = Path.Combine(safeCategory, $"{Guid.NewGuid():N}{ext}");
        var full = Resolve(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using (var target = new FileStream(full, FileMode.CreateNew))
            await file.CopyToAsync(target);

        var original = Path.GetFileName(file.FileName);
        if (original.Length > 190) original = original[^190..];
        return ServiceResult<StoredFile>.Ok(new StoredFile(relative.Replace('\\', '/'), original, GetContentType(relative), file.Length));
    }

    public Stream? Open(string relativePath)
    {
        try
        {
            var full = Resolve(relativePath);
            return File.Exists(full) ? new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
        }
        catch { return null; }
    }

    public void Delete(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        try { var full = Resolve(relativePath); if (File.Exists(full)) File.Delete(full); } catch { /* best effort */ }
    }

    public string GetContentType(string relativePath) => Path.GetExtension(relativePath).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        ".pdf" => "application/pdf",
        _ => "application/octet-stream"
    };

    private string Resolve(string relativePath)
    {
        var full = Path.GetFullPath(Path.Combine(_root, relativePath));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Invalid file path.");
        return full;
    }

    // The first bytes of each allowed type, as (position, expected bytes).
    private static readonly Dictionary<string, (int Offset, byte[] Bytes)[]> Signatures = new()
    {
        [".jpg"] = new[] { (0, new byte[] { 0xFF, 0xD8, 0xFF }) },
        [".jpeg"] = new[] { (0, new byte[] { 0xFF, 0xD8, 0xFF }) },
        [".png"] = new[] { (0, new byte[] { 0x89, 0x50, 0x4E, 0x47 }) },
        [".gif"] = new[] { (0, new byte[] { 0x47, 0x49, 0x46, 0x38 }) },
        [".pdf"] = new[] { (0, new byte[] { 0x25, 0x50, 0x44, 0x46 }) },
        [".webp"] = new[] { (0, new byte[] { 0x52, 0x49, 0x46, 0x46 }), (8, new byte[] { 0x57, 0x45, 0x42, 0x50 }) }
    };

    private static bool SignatureMatches(string ext, byte[] h) =>
        Signatures.TryGetValue(ext, out var parts) && parts.All(p => h.AsSpan(p.Offset, p.Bytes.Length).SequenceEqual(p.Bytes));
}

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<NotificationHub> _hub;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(ApplicationDbContext db, IHubContext<NotificationHub> hub, ILogger<NotificationService> logger)
    { _db = db; _hub = hub; _logger = logger; }

    public async Task<bool> NotifyAsync(string userId, NotificationType type, string title, string message, string? link = null, string? dedupeKey = null)
    {
        if (dedupeKey != null && await _db.Notifications.AnyAsync(n => n.DedupeKey == dedupeKey)) return false;

        var n = new Notification
        {
            RecipientUserId = userId, Type = type, Title = Trim(title, 150), Message = Trim(message, 600),
            LinkUrl = link, DedupeKey = dedupeKey
        };
        _db.Notifications.Add(n);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) when (dedupeKey != null)
        {
            // Lost a race with another worker: the unique index on DedupeKey protected us.
            _db.Entry(n).State = EntityState.Detached;
            return false;
        }
        await PushAsync(n);
        return true;
    }

    public async Task NotifyManyAsync(IEnumerable<string> userIds, NotificationType type, string title, string message, string? link = null)
    {
        var created = userIds.Distinct().Select(id => new Notification
        {
            RecipientUserId = id, Type = type, Title = Trim(title, 150), Message = Trim(message, 600), LinkUrl = link
        }).ToList();
        if (created.Count == 0) return;
        _db.Notifications.AddRange(created);
        await _db.SaveChangesAsync();
        foreach (var n in created) await PushAsync(n);
    }

    public async Task NotifyAdminsAsync(NotificationType type, string title, string message, string? link = null)
    {
        var adminIds = await (from ur in _db.UserRoles
                              join r in _db.Roles on ur.RoleId equals r.Id
                              where r.Name == AppRoles.Admin
                              select ur.UserId).ToListAsync();
        await NotifyManyAsync(adminIds, type, title, message, link);
    }

    public async Task<PagedResult<Notification>> ListAsync(string userId, bool unreadOnly, int page, int pageSize)
    {
        page = Math.Max(1, page);
        var q = _db.Notifications.AsNoTracking().Where(n => n.RecipientUserId == userId);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(n => n.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<Notification> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }

    public Task<List<Notification>> LatestAsync(string userId, int take) =>
        _db.Notifications.AsNoTracking().Where(n => n.RecipientUserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc).Take(take).ToListAsync();

    public Task<int> UnreadCountAsync(string userId) =>
        _db.Notifications.CountAsync(n => n.RecipientUserId == userId && !n.IsRead);

    public async Task<string?> MarkReadAsync(string userId, long id)
    {
        // The recipient filter means nobody can mark someone else's notification.
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.RecipientUserId == userId);
        if (n == null) return null;
        if (!n.IsRead) { n.IsRead = true; n.ReadAtUtc = DateTime.UtcNow; await _db.SaveChangesAsync(); }
        return n.LinkUrl ?? "";
    }

    public async Task MarkAllReadAsync(string userId)
    {
        var unread = await _db.Notifications.Where(n => n.RecipientUserId == userId && !n.IsRead).ToListAsync();
        foreach (var n in unread) { n.IsRead = true; n.ReadAtUtc = DateTime.UtcNow; }
        if (unread.Count > 0) await _db.SaveChangesAsync();
    }

    private async Task PushAsync(Notification n)
    {
        try
        {
            await _hub.Clients.User(n.RecipientUserId).SendAsync("ReceiveNotification", new
            {
                id = n.Id, type = n.Type.ToString(), title = n.Title, message = n.Message, link = n.LinkUrl,
                createdAt = n.CreatedAtUtc.TimeAgo()
            });
        }
        catch (Exception ex)
        {
            // The database is the source of truth, so a failed push must never fail the request.
            _logger.LogWarning(ex, "Could not push notification {Id}", n.Id);
        }
    }

    private static string Trim(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
