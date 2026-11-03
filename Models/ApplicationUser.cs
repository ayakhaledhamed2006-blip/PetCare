namespace PetCare.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    public bool IsVerified { get; set; }
    public bool IsSuspended { get; set; }

    [StringLength(500)]
    public string? SuspensionReason { get; set; }
    public DateTime? SuspendedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public VeterinarianProfile? VeterinarianProfile { get; set; }
}
