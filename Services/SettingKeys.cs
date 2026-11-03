namespace PetCare.Services;

public static class SettingKeys
{
    public const string ReminderLeadMinutes = "Reminders.DefaultLeadMinutes";
    public const string SlotMinutes = "Appointments.SlotMinutes";
    public const string MinLeadHours = "Appointments.MinLeadHours";
    public const string AllowVetRegistration = "Registration.AllowVetRegistration";
    public const string MaxUploadMb = "Uploads.MaxSizeMb";
    public const string MaintenanceBanner = "System.MaintenanceBanner";

    public static readonly Dictionary<string, string> Defaults = new()
    {
        [ReminderLeadMinutes] = "60",
        [SlotMinutes] = "30",
        [MinLeadHours] = "2",
        [AllowVetRegistration] = "true",
        [MaxUploadMb] = "5",
        [MaintenanceBanner] = ""
    };

    public static readonly Dictionary<string, string> Descriptions = new()
    {
        [ReminderLeadMinutes] = "Default minutes before a care task when a reminder notification is sent",
        [SlotMinutes] = "Length of one consultation appointment, in minutes",
        [MinLeadHours] = "Minimum hours between booking and the appointment time",
        [AllowVetRegistration] = "Allow new veterinarians to apply (true or false)",
        [MaxUploadMb] = "Maximum size of one uploaded file, in megabytes",
        [MaintenanceBanner] = "Notice shown to every signed-in user (leave empty to hide)"
    };
}
