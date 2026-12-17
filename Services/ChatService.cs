namespace PetCare.Services;

public class ChatService : IChatService
{
    private static readonly AppointmentStatus[] ChatOpen = { AppointmentStatus.Approved, AppointmentStatus.Completed };
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notify;

    public ChatService(ApplicationDbContext db, INotificationService notify) { _db = db; _notify = notify; }

    /// <summary>Returns the appointment only when the user is the owner or the vet AND chat is allowed for its status.</summary>
    public async Task<Appointment?> GetChatAppointmentAsync(string userId, int appointmentId)
    {
        var a = await _db.Appointments.Include(x => x.Pet).Include(x => x.Owner)
            .Include(x => x.VeterinarianProfile).ThenInclude(v => v!.User)
            .FirstOrDefaultAsync(x => x.Id == appointmentId);
        if (a == null) return null;
        bool participant = a.OwnerId == userId || a.VeterinarianProfile!.UserId == userId;
        return participant && ChatOpen.Contains(a.Status) ? a : null;
    }

    public Task<List<ConsultationMessage>> GetMessagesAsync(int appointmentId) =>
        _db.ConsultationMessages.AsNoTracking().Include(m => m.Sender)
            .Where(m => m.AppointmentId == appointmentId).OrderBy(m => m.SentAtUtc).ToListAsync();

    public async Task<ServiceResult<ConsultationMessage>> SendAsync(string userId, int appointmentId, string content)
    {
        content = (content ?? "").Trim();
        if (content.Length == 0) return ServiceResult<ConsultationMessage>.Fail("Write a message first.");
        if (content.Length > 2000) return ServiceResult<ConsultationMessage>.Fail("Messages can have up to 2000 characters.");

        var a = await GetChatAppointmentAsync(userId, appointmentId);
        if (a == null) return ServiceResult<ConsultationMessage>.Fail("This conversation is not available.");

        var msg = new ConsultationMessage { AppointmentId = appointmentId, SenderId = userId, Content = content };
        _db.ConsultationMessages.Add(msg);
        await _db.SaveChangesAsync();

        await NotifyOtherPersonAsync(a, userId);

        msg.Sender = await _db.Users.FirstAsync(u => u.Id == userId);
        return ServiceResult<ConsultationMessage>.Ok(msg);
    }

    private async Task NotifyOtherPersonAsync(Appointment a, string senderId)
    {
        bool fromOwner = a.OwnerId == senderId;
        var recipient = fromOwner ? a.VeterinarianProfile!.UserId : a.OwnerId;
        var senderName = fromOwner ? a.Owner!.FullName : "Dr. " + a.VeterinarianProfile!.User!.FullName;
        var link = $"/Chat/{a.Id}";

        // One unread "new message" notification per conversation, so a chat does not flood the bell.
        bool pending = await _db.Notifications.AnyAsync(n => n.RecipientUserId == recipient && !n.IsRead &&
                                                             n.Type == NotificationType.Message && n.LinkUrl == link);
        if (!pending)
            await _notify.NotifyAsync(recipient, NotificationType.Message, "New message",
                $"{senderName} sent a message about {a.Pet!.Name}.", link);
    }

    public async Task MarkReadAsync(string userId, int appointmentId)
    {
        var unread = await _db.ConsultationMessages
            .Where(m => m.AppointmentId == appointmentId && m.SenderId != userId && !m.IsRead).ToListAsync();
        foreach (var m in unread) m.IsRead = true;

        var link = $"/Chat/{appointmentId}";
        foreach (var n in await _db.Notifications.Where(n => n.RecipientUserId == userId && !n.IsRead && n.LinkUrl == link).ToListAsync())
        { n.IsRead = true; n.ReadAtUtc = DateTime.UtcNow; }
        await _db.SaveChangesAsync();
    }

    public Task<int> UnreadForVetAsync(string vetUserId) =>
        _db.ConsultationMessages.CountAsync(m => !m.IsRead && m.SenderId != vetUserId &&
                                                 m.Appointment!.VeterinarianProfile!.UserId == vetUserId);
}
