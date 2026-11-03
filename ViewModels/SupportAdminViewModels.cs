namespace PetCare.ViewModels;

public class TicketFormViewModel
{
    [Required(ErrorMessage = "Enter a subject"), StringLength(150)] public string Subject { get; set; } = string.Empty;
    [Required(ErrorMessage = "Describe the problem"), StringLength(3000)] public string Description { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
}

public class ReplyViewModel
{
    public int TicketId { get; set; }
    [Required(ErrorMessage = "Write a message"), StringLength(3000)] public string Message { get; set; } = string.Empty;
}

public class ComplaintFormViewModel
{
    [Required(ErrorMessage = "Enter a subject"), StringLength(150)] public string Subject { get; set; } = string.Empty;
    [Required(ErrorMessage = "Describe what happened"), StringLength(3000)] public string Description { get; set; } = string.Empty;
    [Display(Name = "Related veterinarian (optional)")] public string? AgainstUserId { get; set; }
}

public class ArticleFormViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Enter a title"), StringLength(160)] public string Title { get; set; } = string.Empty;
    [Required(ErrorMessage = "Enter a short summary"), StringLength(300)] public string Summary { get; set; } = string.Empty;
    [Required(ErrorMessage = "Write the article content")] public string Content { get; set; } = string.Empty;
    [Required, StringLength(40)] public string Category { get; set; } = "Health";
    [Display(Name = "Pet type")] public PetSpecies? TargetSpecies { get; set; }
    [Display(Name = "Published")] public bool IsPublished { get; set; } = true;
}

public class AnnouncementFormViewModel
{
    [Required(ErrorMessage = "Enter a title"), StringLength(150)] public string Title { get; set; } = string.Empty;
    [Required(ErrorMessage = "Write the announcement"), StringLength(2000)] public string Body { get; set; } = string.Empty;
    public AnnouncementAudience Audience { get; set; } = AnnouncementAudience.All;
    [DataType(DataType.DateTime), Display(Name = "Show until (optional)")] public DateTime? ExpiresLocal { get; set; }
}

public class SettingItem
{
    public string Key { get; set; } = string.Empty;
    public string? Value { get; set; }
}

public class SettingsViewModel
{
    public List<SettingItem> Items { get; set; } = new();
}

public class ComplaintReviewViewModel
{
    public int Id { get; set; }
    public ComplaintStatus Status { get; set; }
    [StringLength(2000), Display(Name = "Response to the user")] public string? AdminResponse { get; set; }
    [StringLength(500), Display(Name = "Action taken")] public string? ActionTaken { get; set; }
}

public class ReasonViewModel
{
    public string Id { get; set; } = string.Empty;
    [Required(ErrorMessage = "Enter a reason"), StringLength(500)] public string Reason { get; set; } = string.Empty;
}

public class DashboardCard
{
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";
    public string Icon { get; set; } = "";
    public string Tone { get; set; } = "teal";
    public string? Link { get; set; }
}

public class OwnerDashboardViewModel
{
    public string Name { get; set; } = "";
    public List<Pet> Pets { get; set; } = new();
    public List<CareReminder> Reminders { get; set; } = new();
    public List<Appointment> Appointments { get; set; } = new();
    public List<CareArticle> Articles { get; set; } = new();
    public int ActiveReminderCount { get; set; }
    public int OverdueCount { get; set; }
}

public class VetDashboardViewModel
{
    public string Name { get; set; } = "";
    public bool IsVerified { get; set; }
    public int PendingRequests { get; set; }
    public int TodayCount { get; set; }
    public int PatientCount { get; set; }
    public int UnreadMessages { get; set; }
    public List<Appointment> Upcoming { get; set; } = new();
    public List<Appointment> Requests { get; set; } = new();
}

public class AdminDashboardViewModel
{
    public int Owners { get; set; }
    public int Vets { get; set; }
    public int PendingVets { get; set; }
    public int Pets { get; set; }
    public int Appointments { get; set; }
    public int OpenTickets { get; set; }
    public int OpenComplaints { get; set; }
    public int Articles { get; set; }
    public List<(string Label, int Value)> AppointmentsByStatus { get; set; } = new();
    public List<(string Label, int Value)> RegistrationsByDay { get; set; } = new();
    public List<VeterinarianProfile> PendingList { get; set; } = new();
    public List<AuditLog> RecentActivity { get; set; } = new();
}

public class LandingViewModel
{
    public List<CareArticle> Articles { get; set; } = new();
    public int ApprovedVets { get; set; }
}

public class ChatViewModel
{
    public Appointment Appointment { get; set; } = null!;
    public List<ConsultationMessage> Messages { get; set; } = new();
    public string CurrentUserId { get; set; } = "";
    public string OtherName { get; set; } = "";
    public string BackUrl { get; set; } = "/";
}

public class SupportIndexViewModel
{
    public List<SupportTicket> Tickets { get; set; } = new();
    public List<Complaint> Complaints { get; set; } = new();
}
