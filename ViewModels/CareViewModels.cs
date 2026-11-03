using Microsoft.AspNetCore.Mvc.Rendering;

namespace PetCare.ViewModels;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int Total { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
}

public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter your pet's name"), StringLength(80)]
    public string Name { get; set; } = string.Empty;

    public PetSpecies Species { get; set; } = PetSpecies.Dog;
    public PetGender Gender { get; set; } = PetGender.Male;

    [Required(ErrorMessage = "Enter the breed"), StringLength(80)]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the date of birth (an estimate is fine)")]
    [DataType(DataType.Date), NotInFuture, Display(Name = "Date of birth")]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(300), Display(Name = "Health status")]
    public string? HealthStatus { get; set; }

    [Display(Name = "Photo (optional)")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Remove current photo")]
    public bool RemovePhoto { get; set; }

    public string? ExistingPhotoPath { get; set; }
}

public class PetDetailsViewModel
{
    public Pet Pet { get; set; } = null!;
    public List<MedicalRecord> Records { get; set; } = new();
    public List<CareReminder> Reminders { get; set; } = new();
    public List<Appointment> Appointments { get; set; } = new();
}

public class MedicalRecordFormViewModel
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;

    [Display(Name = "Record type")] public RecordType Type { get; set; } = RecordType.Checkup;

    [Required(ErrorMessage = "Enter a title"), StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)] public string? Diagnosis { get; set; }
    [StringLength(1000)] public string? Treatment { get; set; }
    [StringLength(500)] public string? Medication { get; set; }
    [StringLength(2000), Display(Name = "Notes")] public string? Notes { get; set; }

    [Required(ErrorMessage = "Enter the record date"), DataType(DataType.Date), Display(Name = "Record date")]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime? RecordDate { get; set; } = DateTime.Today;

    [DataType(DataType.Date), Display(Name = "Next due date")]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime? NextDueDate { get; set; }

    [Display(Name = "Create a reminder for the next due date")]
    public bool CreateReminder { get; set; }

    [Display(Name = "Attach reports or photos")]
    public List<IFormFile>? Files { get; set; }

    public List<MedicalAttachment> ExistingAttachments { get; set; } = new();
    /// <summary>"Owner" or "Vet" - decides where the form posts and where it returns to.</summary>
    public string Mode { get; set; } = "Owner";
}

public class ReminderFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Choose a pet"), Display(Name = "Pet")]
    public int? PetId { get; set; }

    public ReminderCategory Category { get; set; } = ReminderCategory.Vaccination;

    [Required(ErrorMessage = "Enter a title"), StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)] public string? Notes { get; set; }

    [Required(ErrorMessage = "Choose the due date and time"), DataType(DataType.DateTime), Display(Name = "Due date and time")]
    public DateTime? DueAtLocal { get; set; }

    [Display(Name = "Notify me")] public int NotifyBeforeMinutes { get; set; } = 60;
    public Recurrence Recurrence { get; set; } = Recurrence.None;
    public List<SelectListItem> Pets { get; set; } = new();
}

public class BookAppointmentViewModel
{
    [Required(ErrorMessage = "Choose a veterinarian"), Display(Name = "Veterinarian")]
    public int? VeterinarianProfileId { get; set; }

    [Required(ErrorMessage = "Choose a pet"), Display(Name = "Pet")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Choose a date and time"), DataType(DataType.DateTime), Display(Name = "Date and time")]
    public DateTime? ScheduledLocal { get; set; }

    [Required(ErrorMessage = "Describe the reason for the visit"), StringLength(500), Display(Name = "Reason for the visit")]
    public string Reason { get; set; } = string.Empty;

    public List<SelectListItem> Pets { get; set; } = new();
    public List<SelectListItem> Vets { get; set; } = new();
}

public class VetRespondViewModel
{
    public int Id { get; set; }
    [Required] public string Action { get; set; } = "approve";
    [StringLength(1000)] public string? Note { get; set; }
    [DataType(DataType.DateTime)] public DateTime? ProposedLocal { get; set; }
}

public class VetProfileViewModel
{
    [Required(ErrorMessage = "Enter your specialization"), StringLength(120)]
    public string Specialization { get; set; } = string.Empty;
    [StringLength(150), Display(Name = "Clinic name")] public string? ClinicName { get; set; }
    [Range(0, 60), Display(Name = "Years of experience")] public int YearsExperience { get; set; }
    [StringLength(2000)] public string? Bio { get; set; }
}

public class AvailabilityViewModel
{
    public DayOfWeek Day { get; set; } = DayOfWeek.Sunday;
    [Required] public string Start { get; set; } = "09:00";
    [Required] public string End { get; set; } = "17:00";
}

public class QuizViewModel
{
    public QuizAnswers Answers { get; set; } = new();
    public List<SpeciesRecommendation>? Results { get; set; }
}
