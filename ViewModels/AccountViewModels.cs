namespace PetCare.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Enter your email"), EmailAddress(ErrorMessage = "Enter a valid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your password"), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class RegisterOwnerViewModel
{
    [Required(ErrorMessage = "Enter your full name"), StringLength(120, MinimumLength = 3)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your email"), EmailAddress(ErrorMessage = "Enter a valid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your phone number"), RegularExpression(@"^\+?[0-9]{10,15}$", ErrorMessage = "Enter a valid phone number (10 to 15 digits)")]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a password"), DataType(DataType.Password), StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "The passwords do not match")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class RegisterVetViewModel : RegisterOwnerViewModel
{
    [Required(ErrorMessage = "Enter your specialization"), StringLength(120)]
    public string Specialization { get; set; } = string.Empty;

    [StringLength(150), Display(Name = "Clinic name")]
    public string? ClinicName { get; set; }

    [Range(0, 60, ErrorMessage = "Enter a number between 0 and 60"), Display(Name = "Years of experience")]
    public int YearsExperience { get; set; }

    [StringLength(2000)]
    public string? Bio { get; set; }

    [Required(ErrorMessage = "Upload your CV")] [Display(Name = "CV (PDF or image)")]
    public IFormFile? CvFile { get; set; }

    [Required(ErrorMessage = "Upload your certificate")] [Display(Name = "Veterinary certificate")]
    public IFormFile? CertificateFile { get; set; }

    [Required(ErrorMessage = "Upload your ID card")] [Display(Name = "ID card")]
    public IFormFile? IdCardFile { get; set; }
}

public class ResubmitViewModel
{
    [Required(ErrorMessage = "Upload your CV")] public IFormFile? CvFile { get; set; }
    [Required(ErrorMessage = "Upload your certificate")] public IFormFile? CertificateFile { get; set; }
    [Required(ErrorMessage = "Upload your ID card")] public IFormFile? IdCardFile { get; set; }
}

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Enter your email"), EmailAddress(ErrorMessage = "Enter a valid email address")]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a new password"), DataType(DataType.Password), StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters")]
    [Display(Name = "New password")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "The passwords do not match")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ProfileViewModel
{
    [Required(ErrorMessage = "Enter your full name"), StringLength(120, MinimumLength = 3)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your phone number"), RegularExpression(@"^\+?[0-9]{10,15}$", ErrorMessage = "Enter a valid phone number (10 to 15 digits)")]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Enter your current password"), DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a new password"), DataType(DataType.Password), StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters")]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "The passwords do not match")]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
