namespace PetCare.Interfaces;

public enum UploadKind { Image, Document }
public record StoredFile(string Path, string OriginalName, string ContentType, long Size);
public record UserRow(ApplicationUser User, string Role);
public record VetActivity(int Appointments, int Completed, int Cancelled, int RecordsCreated, int MessagesSent);

public interface IFileStorage
{
    Task<ServiceResult<StoredFile>> SaveAsync(IFormFile file, string category, UploadKind kind);
    Stream? Open(string relativePath);
    string GetContentType(string relativePath);
    void Delete(string? relativePath);
}

public interface ISettingsService
{
    Task<string> GetAsync(string key);
    Task<int> GetIntAsync(string key, int fallback);
    Task<bool> GetBoolAsync(string key, bool fallback);
    Task<Dictionary<string, string>> GetAllAsync();
    Task SetAsync(string key, string value);
}

public interface IAuditService
{
    Task LogAsync(string? userId, string action, string? entityType = null, string? entityId = null, string? details = null);
}

public interface IEmailService
{
    Task SendAsync(string to, string subject, string htmlBody);
}

public interface INotificationService
{
    /// <returns>true when a new notification was created; false when it was a duplicate.</returns>
    Task<bool> NotifyAsync(string userId, NotificationType type, string title, string message, string? link = null, string? dedupeKey = null);
    Task NotifyManyAsync(IEnumerable<string> userIds, NotificationType type, string title, string message, string? link = null);
    Task NotifyAdminsAsync(NotificationType type, string title, string message, string? link = null);
    Task<PagedResult<Notification>> ListAsync(string userId, bool unreadOnly, int page, int pageSize);
    Task<List<Notification>> LatestAsync(string userId, int take);
    Task<int> UnreadCountAsync(string userId);
    Task<string?> MarkReadAsync(string userId, long id);
    Task MarkAllReadAsync(string userId);
}

public interface IPetService
{
    Task<List<Pet>> ListAsync(string ownerId, string? search, PetSpecies? species, string? sort);
    Task<Pet?> GetOwnedAsync(string ownerId, int id);
    Task<ServiceResult<Pet>> CreateAsync(string ownerId, PetFormViewModel vm);
    Task<ServiceResult> UpdateAsync(string ownerId, PetFormViewModel vm);
    Task<ServiceResult> DeleteAsync(string ownerId, int id);
    Task<List<Pet>> ListPatientsAsync(string vetUserId, string? search);
}

public interface IMedicalRecordService
{
    Task<bool> CanAccessPetAsync(string userId, string role, int petId);
    Task<Pet?> GetAccessiblePetAsync(string userId, string role, int petId);
    Task<List<MedicalRecord>> ListForPetAsync(int petId);
    Task<MedicalRecord?> GetAsync(int id);
    Task<bool> CanViewRecordAsync(string userId, string role, MedicalRecord record);
    bool CanModifyRecord(string userId, string role, MedicalRecord record);
    Task<MedicalRecordFormViewModel?> GetFormAsync(string userId, string role, int id);
    Task<ServiceResult<MedicalRecord>> CreateAsync(string userId, string role, MedicalRecordFormViewModel vm);
    Task<ServiceResult> UpdateAsync(string userId, string role, MedicalRecordFormViewModel vm);
    Task<ServiceResult<int>> DeleteAsync(string ownerId, int id);
    Task<ServiceResult<int>> DeleteAttachmentAsync(string userId, string role, int attachmentId);
}

public interface IReminderService
{
    Task<List<CareReminder>> ListAsync(string ownerId, ReminderStatus? status, int? petId, ReminderCategory? category);
    Task<List<CareReminder>> UpcomingAsync(string ownerId, int take);
    Task<CareReminder?> GetAsync(string ownerId, int id);
    Task<ServiceResult> CreateAsync(string ownerId, ReminderFormViewModel vm);
    Task<ServiceResult> UpdateAsync(string ownerId, ReminderFormViewModel vm);
    Task<ServiceResult> CompleteAsync(string ownerId, int id);
    Task<ServiceResult> CancelAsync(string ownerId, int id);
    Task<ServiceResult> DeleteAsync(string ownerId, int id);
}

public interface IReminderProcessor
{
    Task<int> ProcessDueAsync(CancellationToken ct = default);
}

public interface IAppointmentService
{
    Task<List<Appointment>> ListForOwnerAsync(string ownerId, AppointmentStatus? status);
    Task<List<Appointment>> ListForVetAsync(string vetUserId, AppointmentStatus? status);
    Task<Appointment?> GetForParticipantAsync(string userId, int id);
    Task<ServiceResult<Appointment>> BookAsync(string ownerId, BookAppointmentViewModel vm);
    Task<ServiceResult> VetRespondAsync(string vetUserId, VetRespondViewModel vm);
    Task<ServiceResult> OwnerRespondToProposalAsync(string ownerId, int id, bool accept);
    Task<ServiceResult> CancelAsync(string userId, int id, string? reason);
    Task<ServiceResult> CompleteAsync(string vetUserId, int id, string? notes);
}

public interface IChatService
{
    Task<Appointment?> GetChatAppointmentAsync(string userId, int appointmentId);
    Task<List<ConsultationMessage>> GetMessagesAsync(int appointmentId);
    Task<ServiceResult<ConsultationMessage>> SendAsync(string userId, int appointmentId, string content);
    Task MarkReadAsync(string userId, int appointmentId);
    Task<int> UnreadForVetAsync(string vetUserId);
}

public interface IVetService
{
    Task<VeterinarianProfile?> GetByUserAsync(string userId);
    Task<VeterinarianProfile?> GetAsync(int id);
    Task<ServiceResult> ApplyAsync(ApplicationUser user, RegisterVetViewModel vm);
    Task<ServiceResult> ResubmitAsync(string userId, ResubmitViewModel vm);
    Task<ServiceResult> UpdateProfileAsync(string userId, VetProfileViewModel vm);
    Task<ServiceResult> AddAvailabilityAsync(string userId, DayOfWeek day, string start, string end);
    Task<ServiceResult> RemoveAvailabilityAsync(string userId, int id);
    Task<List<VeterinarianProfile>> ListApprovedAsync(string? search);
    Task<PagedResult<VeterinarianProfile>> ListAsync(ApprovalStatus? status, string? search, int page, int pageSize);
    Task<ServiceResult> ReviewAsync(string adminId, int profileId, bool approve, string? reason);
    Task<ServiceResult> SetVerifiedAsync(string adminId, int profileId, bool verified);
    Task<VetActivity> GetActivityAsync(int profileId);
}

public interface IContentService
{
    Task<PagedResult<CareArticle>> SearchAsync(string? q, string? category, PetSpecies? species, bool publishedOnly, int page, int pageSize);
    Task<CareArticle?> GetBySlugAsync(string slug, bool publishedOnly);
    Task<CareArticle?> GetByIdAsync(int id);
    Task<List<CareArticle>> LatestAsync(int take);
    Task<List<CareArticle>> PersonalizedForOwnerAsync(string ownerId, int take);
    Task<ServiceResult> SaveAsync(string adminId, ArticleFormViewModel vm);
    Task<ServiceResult> DeleteAsync(string adminId, int id);
    Task<ServiceResult> TogglePublishAsync(string adminId, int id);
}

public interface ISupportService
{
    Task<ServiceResult<SupportTicket>> CreateTicketAsync(string userId, TicketFormViewModel vm);
    Task<List<SupportTicket>> ListTicketsAsync(string userId);
    Task<PagedResult<SupportTicket>> ListAllTicketsAsync(TicketStatus? status, int page, int pageSize);
    Task<SupportTicket?> GetTicketAsync(int id, string userId, bool isAdmin);
    Task<ServiceResult> ReplyAsync(string userId, bool isStaff, ReplyViewModel vm);
    Task<ServiceResult> SetTicketStatusAsync(string adminId, int id, TicketStatus status);
    Task<ServiceResult> CreateComplaintAsync(string userId, ComplaintFormViewModel vm);
    Task<List<Complaint>> ListMyComplaintsAsync(string userId);
    Task<Complaint?> GetComplaintAsync(int id, string userId, bool isAdmin);
    Task<PagedResult<Complaint>> ListAllComplaintsAsync(ComplaintStatus? status, int page, int pageSize);
    Task<ServiceResult> ReviewComplaintAsync(string adminId, ComplaintReviewViewModel vm);
}

public interface IAdminService
{
    Task<AdminDashboardViewModel> GetDashboardAsync();
    Task<PagedResult<UserRow>> ListUsersAsync(string? search, string? role, int page, int pageSize);
    Task<ServiceResult> SuspendAsync(string adminId, string userId, string reason);
    Task<ServiceResult> UnsuspendAsync(string adminId, string userId);
    Task<ServiceResult> SetVerifiedAsync(string adminId, string userId, bool verified);
    Task<List<Announcement>> ListAnnouncementsAsync();
    Task<ServiceResult> CreateAnnouncementAsync(string adminId, AnnouncementFormViewModel vm);
    Task<ServiceResult> DeleteAnnouncementAsync(string adminId, int id);
    Task<List<Announcement>> ActiveAnnouncementsAsync(string role);
    Task<PagedResult<AuditLog>> ListAuditAsync(string? search, int page, int pageSize);
    Task<ServiceResult> SaveSettingsAsync(string adminId, SettingsViewModel vm);
}
