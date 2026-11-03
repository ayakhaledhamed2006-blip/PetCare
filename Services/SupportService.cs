namespace PetCare.Services;

public class SupportService : ISupportService
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notify;
    private readonly IAuditService _audit;

    public SupportService(ApplicationDbContext db, INotificationService notify, IAuditService audit)
    { _db = db; _notify = notify; _audit = audit; }

    // ---------- tickets ----------
    public async Task<ServiceResult<SupportTicket>> CreateTicketAsync(string userId, TicketFormViewModel vm)
    {
        var t = new SupportTicket { UserId = userId, Subject = vm.Subject.Trim(), Description = vm.Description.Trim(), Priority = vm.Priority };
        _db.SupportTickets.Add(t);
        await _db.SaveChangesAsync();
        var name = await _db.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstAsync();
        await _notify.NotifyAdminsAsync(NotificationType.Support, "New support ticket", $"{name}: {t.Subject}", $"/Admin/Tickets/Details/{t.Id}");
        return ServiceResult<SupportTicket>.Ok(t);
    }

    public Task<List<SupportTicket>> ListTicketsAsync(string userId) =>
        _db.SupportTickets.AsNoTracking().Where(t => t.UserId == userId).OrderByDescending(t => t.CreatedAtUtc).ToListAsync();

    public async Task<PagedResult<SupportTicket>> ListAllTicketsAsync(TicketStatus? status, int page, int pageSize)
    {
        page = Math.Max(1, page);
        var q = _db.SupportTickets.AsNoTracking().Include(t => t.User).AsQueryable();
        if (status.HasValue) q = q.Where(t => t.Status == status.Value);
        var total = await q.CountAsync();
        var items = await q.OrderBy(t => t.Status).ThenByDescending(t => t.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<SupportTicket> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }

    public async Task<SupportTicket?> GetTicketAsync(int id, string userId, bool isAdmin)
    {
        var t = await _db.SupportTickets.Include(x => x.User).Include(x => x.Replies).ThenInclude(r => r.Author)
            .FirstOrDefaultAsync(x => x.Id == id);
        return t != null && (isAdmin || t.UserId == userId) ? t : null;
    }

    public async Task<ServiceResult> ReplyAsync(string userId, bool isStaff, ReplyViewModel vm)
    {
        var t = await GetTicketAsync(vm.TicketId, userId, isStaff);
        if (t == null) return ServiceResult.Fail("Ticket not found.");
        if (t.Status == TicketStatus.Closed) return ServiceResult.Fail("This ticket is closed.");

        _db.SupportTicketReplies.Add(new SupportTicketReply { TicketId = t.Id, AuthorId = userId, Message = vm.Message.Trim(), IsStaff = isStaff });
        t.UpdatedAtUtc = DateTime.UtcNow;
        if (isStaff && t.Status == TicketStatus.Open) t.Status = TicketStatus.InProgress;
        if (!isStaff && t.Status == TicketStatus.Resolved) t.Status = TicketStatus.Open; // user answered: reopen
        await _db.SaveChangesAsync();

        if (isStaff)
            await _notify.NotifyAsync(t.UserId, NotificationType.Support, "Support replied to your ticket", t.Subject, $"/Support/Ticket/{t.Id}");
        else
            await _notify.NotifyAdminsAsync(NotificationType.Support, "Ticket updated by user", t.Subject, $"/Admin/Tickets/Details/{t.Id}");
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetTicketStatusAsync(string adminId, int id, TicketStatus status)
    {
        var t = await _db.SupportTickets.FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return ServiceResult.Fail("Ticket not found.");
        t.Status = status; t.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _notify.NotifyAsync(t.UserId, NotificationType.Support, "Ticket status changed", $"\"{t.Subject}\" is now {status.Pretty().ToLower()}.", $"/Support/Ticket/{t.Id}");
        await _audit.LogAsync(adminId, "Ticket status changed", nameof(SupportTicket), id.ToString(), status.ToString());
        return ServiceResult.Ok();
    }

    // ---------- complaints ----------
    public async Task<ServiceResult> CreateComplaintAsync(string userId, ComplaintFormViewModel vm)
    {
        string? against = null;
        if (!string.IsNullOrEmpty(vm.AgainstUserId))
        {
            if (vm.AgainstUserId == userId) return ServiceResult.Fail("You cannot file a complaint about yourself.");
            if (!await _db.Users.AnyAsync(u => u.Id == vm.AgainstUserId)) return ServiceResult.Fail("The selected user does not exist.");
            against = vm.AgainstUserId;
        }
        var c = new Complaint { SubmittedById = userId, AgainstUserId = against, Subject = vm.Subject.Trim(), Description = vm.Description.Trim() };
        _db.Complaints.Add(c);
        await _db.SaveChangesAsync();
        await _notify.NotifyAdminsAsync(NotificationType.Complaint, "New complaint", c.Subject, $"/Admin/Complaints/Details/{c.Id}");
        return ServiceResult.Ok();
    }

    public Task<List<Complaint>> ListMyComplaintsAsync(string userId) =>
        _db.Complaints.AsNoTracking().Include(c => c.AgainstUser).Where(c => c.SubmittedById == userId)
            .OrderByDescending(c => c.CreatedAtUtc).ToListAsync();

    public async Task<Complaint?> GetComplaintAsync(int id, string userId, bool isAdmin)
    {
        var c = await _db.Complaints.Include(x => x.SubmittedBy).Include(x => x.AgainstUser).Include(x => x.ResolvedBy)
            .FirstOrDefaultAsync(x => x.Id == id);
        return c != null && (isAdmin || c.SubmittedById == userId) ? c : null;
    }

    public async Task<PagedResult<Complaint>> ListAllComplaintsAsync(ComplaintStatus? status, int page, int pageSize)
    {
        page = Math.Max(1, page);
        var q = _db.Complaints.AsNoTracking().Include(c => c.SubmittedBy).Include(c => c.AgainstUser).AsQueryable();
        if (status.HasValue) q = q.Where(c => c.Status == status.Value);
        var total = await q.CountAsync();
        var items = await q.OrderBy(c => c.Status).ThenByDescending(c => c.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<Complaint> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }

    public async Task<ServiceResult> ReviewComplaintAsync(string adminId, ComplaintReviewViewModel vm)
    {
        var c = await _db.Complaints.FirstOrDefaultAsync(x => x.Id == vm.Id);
        if (c == null) return ServiceResult.Fail("Complaint not found.");
        c.Status = vm.Status; c.AdminResponse = vm.AdminResponse?.Trim(); c.ActionTaken = vm.ActionTaken?.Trim();
        if (vm.Status is ComplaintStatus.Resolved or ComplaintStatus.Dismissed)
        { c.ResolvedById = adminId; c.ResolvedAtUtc = DateTime.UtcNow; }
        await _db.SaveChangesAsync();
        await _notify.NotifyAsync(c.SubmittedById, NotificationType.Complaint, "Your complaint was updated",
            $"\"{c.Subject}\" is now {vm.Status.Pretty().ToLower()}.", $"/Support/Complaint/{c.Id}");
        await _audit.LogAsync(adminId, "Complaint reviewed", nameof(Complaint), c.Id.ToString(), vm.Status.ToString());
        return ServiceResult.Ok();
    }
}
