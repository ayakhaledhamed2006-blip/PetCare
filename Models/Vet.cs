namespace PetCare.Models;

public class VeterinarianProfile
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(120)] public string Specialization { get; set; } = string.Empty;
    [StringLength(150)] public string? ClinicName { get; set; }
    [StringLength(2000)] public string? Bio { get; set; }
    public int YearsExperience { get; set; }

    [StringLength(300)] public string? CvPath { get; set; }
    [StringLength(300)] public string? CertificatePath { get; set; }
    [StringLength(300)] public string? IdCardPath { get; set; }

    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;
    [StringLength(500)] public string? RejectionReason { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewedByUserId { get; set; }
    public bool IsVerified { get; set; }

    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

public class VetAvailability
{
    public int Id { get; set; }
    public int VeterinarianProfileId { get; set; }
    public VeterinarianProfile? VeterinarianProfile { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}

public class Appointment
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public Pet? Pet { get; set; }
    [Required] public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }
    public int VeterinarianProfileId { get; set; }
    public VeterinarianProfile? VeterinarianProfile { get; set; }

    public DateTime ScheduledStartUtc { get; set; }
    public int DurationMinutes { get; set; } = 30;
    [Required, StringLength(500)] public string Reason { get; set; } = string.Empty;
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Requested;
    [StringLength(1000)] public string? VetNotes { get; set; }
    public DateTime? ProposedStartUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<ConsultationMessage> Messages { get; set; } = new List<ConsultationMessage>();

    [NotMapped] public DateTime ScheduledEndUtc => ScheduledStartUtc.AddMinutes(DurationMinutes);
}

public class ConsultationMessage
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    [Required] public string SenderId { get; set; } = string.Empty;
    public ApplicationUser? Sender { get; set; }
    [Required, StringLength(2000)] public string Content { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }
}
