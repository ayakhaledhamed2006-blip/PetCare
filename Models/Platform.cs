namespace PetCare.Models;

public class Notification
{
    public long Id { get; set; }
    [Required] public string RecipientUserId { get; set; } = string.Empty;
    public ApplicationUser? Recipient { get; set; }
    public NotificationType Type { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(600)] public string Message { get; set; } = string.Empty;
    [StringLength(300)] public string? LinkUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAtUtc { get; set; }
    /// <summary>Unique key that prevents the same event from producing two notifications.</summary>
    [StringLength(200)] public string? DedupeKey { get; set; }
}

public class CareArticle
{
    public int Id { get; set; }
    [Required, StringLength(160)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(180)] public string Slug { get; set; } = string.Empty;
    [Required, StringLength(300)] public string Summary { get; set; } = string.Empty;
    [Required] public string Content { get; set; } = string.Empty;
    [Required, StringLength(40)] public string Category { get; set; } = "Health";
    public PetSpecies? TargetSpecies { get; set; }
    public bool IsPublished { get; set; }
    public string? AuthorId { get; set; }
    public ApplicationUser? Author { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

public class Complaint
{
    public int Id { get; set; }
    [Required] public string SubmittedById { get; set; } = string.Empty;
    public ApplicationUser? SubmittedBy { get; set; }
    public string? AgainstUserId { get; set; }
    public ApplicationUser? AgainstUser { get; set; }
    [Required, StringLength(150)] public string Subject { get; set; } = string.Empty;
    [Required, StringLength(3000)] public string Description { get; set; } = string.Empty;
    public ComplaintStatus Status { get; set; } = ComplaintStatus.Submitted;
    [StringLength(2000)] public string? AdminResponse { get; set; }
    [StringLength(500)] public string? ActionTaken { get; set; }
    public string? ResolvedById { get; set; }
    public ApplicationUser? ResolvedBy { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }
}

public class SupportTicket
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    [Required, StringLength(150)] public string Subject { get; set; } = string.Empty;
    [Required, StringLength(3000)] public string Description { get; set; } = string.Empty;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public ICollection<SupportTicketReply> Replies { get; set; } = new List<SupportTicketReply>();
}

public class SupportTicketReply
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public SupportTicket? Ticket { get; set; }
    [Required] public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser? Author { get; set; }
    [Required, StringLength(3000)] public string Message { get; set; } = string.Empty;
    public bool IsStaff { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Announcement
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(2000)] public string Body { get; set; } = string.Empty;
    public AnnouncementAudience Audience { get; set; } = AnnouncementAudience.All;
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAtUtc { get; set; }
    [Required] public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser? CreatedBy { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class SystemSetting
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Key { get; set; } = string.Empty;
    [StringLength(500)] public string Value { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public long Id { get; set; }
    public string? UserId { get; set; }
    [StringLength(120)] public string? UserName { get; set; }
    [Required, StringLength(80)] public string Action { get; set; } = string.Empty;
    [StringLength(60)] public string? EntityType { get; set; }
    [StringLength(60)] public string? EntityId { get; set; }
    [StringLength(500)] public string? Details { get; set; }
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}
