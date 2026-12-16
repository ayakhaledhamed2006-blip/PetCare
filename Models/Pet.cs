namespace PetCare.Models;

public class Pet
{
    public int Id { get; set; }

    [Required] public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    [Required, StringLength(80)] public string Name { get; set; } = string.Empty;
    public PetSpecies Species { get; set; }
    public PetGender Gender { get; set; }
    [Required, StringLength(80)] public string Breed { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    [StringLength(300)] public string? PhotoPath { get; set; }
    [StringLength(300)] public string? HealthStatus { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
    public ICollection<CareReminder> Reminders { get; set; } = new List<CareReminder>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [NotMapped]
    public string AgeText => AgeHelper.Describe(DateOfBirth);
}

public class MedicalRecord
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public RecordType Type { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = string.Empty;
    [StringLength(1000)] public string? Diagnosis { get; set; }
    [StringLength(1000)] public string? Treatment { get; set; }
    [StringLength(500)] public string? Medication { get; set; }
    [StringLength(2000)] public string? Notes { get; set; }
    public DateTime RecordDate { get; set; }
    public DateTime? NextDueDate { get; set; }

    [Required] public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser? CreatedBy { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<MedicalAttachment> Attachments { get; set; } = new List<MedicalAttachment>();
}

public class MedicalAttachment
{
    public int Id { get; set; }
    public int MedicalRecordId { get; set; }
    public MedicalRecord? MedicalRecord { get; set; }

    [Required, StringLength(300)] public string StoredPath { get; set; } = string.Empty;
    [Required, StringLength(200)] public string OriginalName { get; set; } = string.Empty;
    [StringLength(100)] public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}

public class CareReminder
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public ReminderCategory Category { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = string.Empty;
    [StringLength(500)] public string? Notes { get; set; }

    /// <summary>When the care task is due (UTC).</summary>
    public DateTime DueAtUtc { get; set; }
    public int NotifyBeforeMinutes { get; set; } = 60;
    /// <summary>Stored copy of DueAtUtc - NotifyBeforeMinutes so the background worker can index on it.</summary>
    public DateTime NotifyAtUtc { get; set; }
    public Recurrence Recurrence { get; set; }
    /// <summary>The original day of the month (local time) of a monthly or yearly reminder. A shorter month
    /// uses its last day, and the next month returns to this day. Null until the first repeat.</summary>
    public int? RecurrenceDay { get; set; }
    public ReminderStatus Status { get; set; } = ReminderStatus.Active;
    public bool NotificationSent { get; set; }
    public DateTime? NotificationSentAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
