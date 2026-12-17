using System.Text;
using System.Text.RegularExpressions;

namespace PetCare.Helpers;

/// <summary>All dates are stored in UTC. This class converts to/from the configured display time zone.</summary>
public static class AppTime
{
    public static TimeZoneInfo Zone { get; private set; } = TimeZoneInfo.Utc;

    public static void Configure(string? timeZoneId)
    {
        try { Zone = TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(timeZoneId) ? "UTC" : timeZoneId); }
        catch { Zone = TimeZoneInfo.Utc; }
    }

    public static DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public static DateTime ToUtc(DateTime local)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (Zone.IsInvalidTime(unspecified)) unspecified = unspecified.AddHours(1);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, Zone);
    }

    public static DateTime NowLocal => ToLocal(DateTime.UtcNow);
}

public static class DateExtensions
{
    public static string ToLocalString(this DateTime utc, string format = "dd MMM yyyy, HH:mm") =>
        AppTime.ToLocal(utc).ToString(format);

    public static string ToLocalString(this DateTime? utc, string format = "dd MMM yyyy, HH:mm") =>
        utc.HasValue ? AppTime.ToLocal(utc.Value).ToString(format) : "—";

    public static string TimeAgo(this DateTime utc)
    {
        var span = DateTime.UtcNow - utc;
        if (span.TotalSeconds < 60) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours} h ago";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays} d ago";
        return AppTime.ToLocal(utc).ToString("dd MMM yyyy");
    }
}

public static class AgeHelper
{
    /// <summary>A pet cannot be older than this many years.</summary>
    public const int MaxYears = 40;

    public static DateTime EarliestBirthDate => DateTime.Today.AddYears(-MaxYears);

    /// <summary>Returns the error message for an invalid date of birth, or null when the date is valid.</summary>
    public static string? BirthDateError(DateTime? dob)
    {
        if (!dob.HasValue) return "Enter the date of birth.";
        if (dob.Value.Date > DateTime.Today) return "The date of birth cannot be in the future.";
        if (dob.Value.Date < EarliestBirthDate) return $"The date of birth cannot be more than {MaxYears} years ago.";
        return null;
    }

    public static string Describe(DateTime dob)
    {
        var today = DateTime.Today;
        if (dob > today) return "Not born yet";
        int months = (today.Year - dob.Year) * 12 + today.Month - dob.Month;
        if (today.Day < dob.Day) months--;
        if (months < 1) return "Under 1 month";
        if (months < 24) return months == 1 ? "1 month" : $"{months} months";
        int years = months / 12;
        return $"{years} years";
    }

    public static int Months(DateTime dob)
    {
        var today = DateTime.Today;
        int months = (today.Year - dob.Year) * 12 + today.Month - dob.Month;
        if (today.Day < dob.Day) months--;
        return Math.Max(0, months);
    }
}

public static class UiHelpers
{
    /// <summary>Splits PascalCase names: "RescheduleProposed" -> "Reschedule proposed".</summary>
    public static string Pretty(this Enum value) => PrettyString(value.ToString());

    public static string PrettyString(string s)
    {
        var spaced = Regex.Replace(s, "([a-z])([A-Z])", "$1 $2");
        return spaced.Length > 1 ? char.ToUpper(spaced[0]) + spaced[1..].ToLowerInvariant() : spaced;
    }

    public static string BadgeClass(string status) => status switch
    {
        "Approved" or "Completed" or "Resolved" or "Active" or "Verified" => "badge-soft-success",
        "Pending" or "Requested" or "Open" or "Submitted" or "UnderReview" or "InProgress" => "badge-soft-warning",
        "Rejected" or "Cancelled" or "Dismissed" or "Suspended" or "High" => "badge-soft-danger",
        "RescheduleProposed" => "badge-soft-info",
        _ => "badge-soft-neutral"
    };

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1 ? parts[0][..1].ToUpper() : (parts[0][..1] + parts[^1][..1]).ToUpper();
    }

    public static string CategoryIcon(string category) => category switch
    {
        "Vaccination" => "bi-shield-plus",
        "Medication" => "bi-capsule",
        "Checkup" => "bi-clipboard2-pulse",
        "Feeding" => "bi-cup-hot",
        "Grooming" => "bi-scissors",
        "Appointment" => "bi-calendar-check",
        "Treatment" => "bi-bandaid",
        "Surgery" => "bi-heart-pulse",
        "ChronicCondition" => "bi-activity",
        _ => "bi-journal-medical"
    };

    public static string Slugify(string text)
    {
        var normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in normalized)
        {
            if (char.IsLetterOrDigit(c) && c < 128) sb.Append(c);
            else if (char.IsWhiteSpace(c) || c == '-' || c == '_') sb.Append('-');
        }
        var slug = Regex.Replace(sb.ToString(), "-{2,}", "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
    }
}

public class PagerModel
{
    public int Page { get; }
    public int TotalPages { get; }
    public PagerModel(int page, int totalPages) { Page = page; TotalPages = totalPages; }
}

/// <summary>Validation attribute: date must not be in the future.</summary>
public class NotInFutureAttribute : ValidationAttribute
{
    public NotInFutureAttribute() : base("The date cannot be in the future.") { }
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is DateTime dt && dt.Date > DateTime.Today) return new ValidationResult(ErrorMessage);
        return ValidationResult.Success;
    }
}
