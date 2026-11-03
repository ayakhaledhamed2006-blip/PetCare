namespace PetCare.Models;

public static class AppRoles
{
    public const string PetOwner = "PetOwner";
    public const string Veterinarian = "Veterinarian";
    public const string Admin = "Admin";
    public static readonly string[] All = { PetOwner, Veterinarian, Admin };
}

public enum PetSpecies { Dog, Cat }
public enum PetGender { Male, Female }
public enum RecordType { Vaccination, Treatment, Checkup, Medication, Surgery, ChronicCondition, Other }
public enum ReminderCategory { Vaccination, Medication, Checkup, Feeding, Grooming, Appointment }
public enum ReminderStatus { Active, Completed, Cancelled }
public enum Recurrence { None, Daily, Weekly, Monthly, Yearly }
public enum ApprovalStatus { Pending, Approved, Rejected }
public enum AppointmentStatus { Requested, Approved, Rejected, RescheduleProposed, Cancelled, Completed }
public enum NotificationType { Reminder, MedicalRecord, Appointment, VetApproval, Announcement, Support, Complaint, Message, System }
public enum TicketStatus { Open, InProgress, Resolved, Closed }
public enum TicketPriority { Low, Normal, High }
public enum ComplaintStatus { Submitted, UnderReview, Resolved, Dismissed }
public enum AnnouncementAudience { All, Owners, Vets }
