namespace PetCare.Services;

public class AdminService : IAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly INotificationService _notify;
    private readonly ISettingsService _settings;
    private readonly IAuditService _audit;

    public AdminService(ApplicationDbContext db, UserManager<ApplicationUser> users, INotificationService notify,
        ISettingsService settings, IAuditService audit)
    { _db = db; _users = users; _notify = notify; _settings = settings; _audit = audit; }

    private IQueryable<string> UserIdsInRole(string role) =>
        from ur in _db.UserRoles join r in _db.Roles on ur.RoleId equals r.Id where r.Name == role select ur.UserId;

    public async Task<AdminDashboardViewModel> GetDashboardAsync()
    {
        var vm = new AdminDashboardViewModel
        {
            Owners = await UserIdsInRole(AppRoles.PetOwner).CountAsync(),
            Vets = await _db.VeterinarianProfiles.CountAsync(v => v.ApprovalStatus == ApprovalStatus.Approved),
            PendingVets = await _db.VeterinarianProfiles.CountAsync(v => v.ApprovalStatus == ApprovalStatus.Pending),
            Pets = await _db.Pets.CountAsync(p => !p.IsDeleted),
            Appointments = await _db.Appointments.CountAsync(),
            OpenTickets = await _db.SupportTickets.CountAsync(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress),
            OpenComplaints = await _db.Complaints.CountAsync(c => c.Status == ComplaintStatus.Submitted || c.Status == ComplaintStatus.UnderReview),
            Articles = await _db.CareArticles.CountAsync(a => a.IsPublished),
            PendingList = await _db.VeterinarianProfiles.AsNoTracking().Include(v => v.User)
                .Where(v => v.ApprovalStatus == ApprovalStatus.Pending).OrderBy(v => v.SubmittedAtUtc).Take(5).ToListAsync(),
            RecentActivity = await _db.AuditLogs.AsNoTracking().OrderByDescending(a => a.TimestampUtc).Take(8).ToListAsync()
        };

        var byStatus = await _db.Appointments.GroupBy(a => a.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        vm.AppointmentsByStatus = byStatus.OrderBy(x => x.Key).Select(x => (x.Key.Pretty(), x.Count)).ToList();

        // Registrations over the last 7 days (display time zone).
        var since = DateTime.UtcNow.Date.AddDays(-7);
        var created = await _db.Users.Where(u => u.CreatedAtUtc >= since).Select(u => u.CreatedAtUtc).ToListAsync();
        for (int i = 6; i >= 0; i--)
        {
            var day = AppTime.NowLocal.Date.AddDays(-i);
            vm.RegistrationsByDay.Add((day.ToString("ddd dd"), created.Count(c => AppTime.ToLocal(c).Date == day)));
        }
        return vm;
    }

    public async Task<PagedResult<UserRow>> ListUsersAsync(string? search, string? role, int page, int pageSize)
    {
        page = Math.Max(1, page);
        var q = from u in _db.Users.AsNoTracking()
                join ur in _db.UserRoles on u.Id equals ur.UserId
                join r in _db.Roles on ur.RoleId equals r.Id
                select new { User = u, Role = r.Name! };
        if (!string.IsNullOrWhiteSpace(role)) q = q.Where(x => x.Role == role);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(x => x.User.FullName.Contains(s) || x.User.Email!.Contains(s));
        }
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.User.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<UserRow>
        {
            Items = rows.Select(x => new UserRow(x.User, x.Role)).ToList(), Page = page, PageSize = pageSize, Total = total
        };
    }

    public async Task<ServiceResult> SuspendAsync(string adminId, string userId, string reason)
    {
        if (adminId == userId) return ServiceResult.Fail("You cannot suspend your own account.");
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return ServiceResult.Fail("User not found.");
        if (await _users.IsInRoleAsync(user, AppRoles.Admin)) return ServiceResult.Fail("Administrator accounts cannot be suspended here.");

        user.IsSuspended = true; user.SuspensionReason = reason.Trim(); user.SuspendedAtUtc = DateTime.UtcNow;
        await _users.UpdateAsync(user);
        await _users.UpdateSecurityStampAsync(user); // signs the user out on their next request
        await _audit.LogAsync(adminId, "User suspended", "User", userId, reason);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UnsuspendAsync(string adminId, string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return ServiceResult.Fail("User not found.");
        user.IsSuspended = false; user.SuspensionReason = null; user.SuspendedAtUtc = null;
        await _users.UpdateAsync(user);
        await _audit.LogAsync(adminId, "User reinstated", "User", userId);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetVerifiedAsync(string adminId, string userId, bool verified)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return ServiceResult.Fail("User not found.");
        user.IsVerified = verified;
        await _users.UpdateAsync(user);
        await _audit.LogAsync(adminId, verified ? "User verified" : "User verification removed", "User", userId);
        return ServiceResult.Ok();
    }

    public Task<List<Announcement>> ListAnnouncementsAsync() =>
        _db.Announcements.AsNoTracking().Include(a => a.CreatedBy).OrderByDescending(a => a.CreatedAtUtc).ToListAsync();

    public async Task<ServiceResult> CreateAnnouncementAsync(string adminId, AnnouncementFormViewModel vm)
    {
        DateTime? expires = vm.ExpiresLocal.HasValue ? AppTime.ToUtc(vm.ExpiresLocal.Value) : null;
        if (expires.HasValue && expires <= DateTime.UtcNow) return ServiceResult.Fail("The end date must be in the future.");

        var a = new Announcement { Title = vm.Title.Trim(), Body = vm.Body.Trim(), Audience = vm.Audience, ExpiresAtUtc = expires, CreatedById = adminId };
        _db.Announcements.Add(a);
        await _db.SaveChangesAsync();

        IEnumerable<string> recipients = vm.Audience switch
        {
            AnnouncementAudience.Owners => await UserIdsInRole(AppRoles.PetOwner).ToListAsync(),
            AnnouncementAudience.Vets => await UserIdsInRole(AppRoles.Veterinarian).ToListAsync(),
            _ => await UserIdsInRole(AppRoles.PetOwner).Concat(UserIdsInRole(AppRoles.Veterinarian)).ToListAsync()
        };
        await _notify.NotifyManyAsync(recipients.Where(id => id != adminId), NotificationType.Announcement, a.Title, a.Body, "/");
        await _audit.LogAsync(adminId, "Announcement sent", nameof(Announcement), a.Id.ToString(), a.Title);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAnnouncementAsync(string adminId, int id)
    {
        var a = await _db.Announcements.FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return ServiceResult.Fail("Announcement not found.");
        _db.Announcements.Remove(a);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(adminId, "Announcement deleted", nameof(Announcement), id.ToString(), a.Title);
        return ServiceResult.Ok();
    }

    public async Task<List<Announcement>> ActiveAnnouncementsAsync(string role)
    {
        var now = DateTime.UtcNow;
        var audiences = role switch
        {
            AppRoles.PetOwner => new[] { AnnouncementAudience.All, AnnouncementAudience.Owners },
            AppRoles.Veterinarian => new[] { AnnouncementAudience.All, AnnouncementAudience.Vets },
            _ => new[] { AnnouncementAudience.All, AnnouncementAudience.Owners, AnnouncementAudience.Vets }
        };
        return await _db.Announcements.AsNoTracking()
            .Where(a => a.StartsAtUtc <= now && (a.ExpiresAtUtc == null || a.ExpiresAtUtc > now) && audiences.Contains(a.Audience))
            .OrderByDescending(a => a.CreatedAtUtc).Take(3).ToListAsync();
    }

    public async Task<PagedResult<AuditLog>> ListAuditAsync(string? search, int page, int pageSize)
    {
        page = Math.Max(1, page);
        var q = _db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(a => a.Action.Contains(s) || (a.UserName != null && a.UserName.Contains(s)) || (a.Details != null && a.Details.Contains(s)));
        }
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(a => a.TimestampUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<AuditLog> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }

    public async Task<ServiceResult> SaveSettingsAsync(string adminId, SettingsViewModel vm)
    {
        foreach (var item in vm.Items)
        {
            if (!SettingKeys.Defaults.ContainsKey(item.Key)) return ServiceResult.Fail($"Unknown setting \"{item.Key}\".");
            var value = (item.Value ?? "").Trim();
            var error = SettingError(item.Key, value);
            if (error != null) return ServiceResult.Fail(error);
            await _settings.SetAsync(item.Key, value);
        }
        await _audit.LogAsync(adminId, "Settings changed", "SystemSetting");
        return ServiceResult.Ok();
    }

    private static string? SettingError(string key, string value) => key switch
    {
        SettingKeys.ReminderLeadMinutes => Unless(ReminderMath.AllowedLeadMinutes.Contains(ToInt(value)),
            "Reminder lead time must be one of: " + string.Join(", ", ReminderMath.AllowedLeadMinutes) + " minutes."),
        SettingKeys.SlotMinutes => Unless(ToInt(value) is >= 10 and <= 120, "Appointment length must be between 10 and 120 minutes."),
        SettingKeys.MinLeadHours => Unless(ToInt(value) is >= 0 and <= 72, "Minimum booking lead time must be between 0 and 72 hours."),
        SettingKeys.MaxUploadMb => Unless(ToInt(value) is >= 1 and <= 20, "Maximum upload size must be between 1 and 20 MB."),
        SettingKeys.AllowVetRegistration => Unless(bool.TryParse(value, out _), "Allow vet registration must be true or false."),
        SettingKeys.MaintenanceBanner => Unless(value.Length <= 300, "The notice can have up to 300 characters."),
        _ => null
    };

    private static string? Unless(bool valid, string error) => valid ? null : error;

    // -1 is outside every allowed range, so text that is not a number is rejected.
    private static int ToInt(string value) => int.TryParse(value, out var n) ? n : -1;
}
