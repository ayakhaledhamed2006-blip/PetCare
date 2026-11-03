namespace PetCare.Authorization;

/// <summary>Policy "ApprovedVet": the user is a veterinarian whose application was approved and who is not suspended.</summary>
public class ApprovedVetRequirement : IAuthorizationRequirement { }

public class ApprovedVetHandler : AuthorizationHandler<ApprovedVetRequirement>
{
    private readonly ApplicationDbContext _db;
    public ApprovedVetHandler(ApplicationDbContext db) => _db = db;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ApprovedVetRequirement requirement)
    {
        if (!context.User.IsInRole(AppRoles.Veterinarian)) return;
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return;
        var ok = await _db.VeterinarianProfiles.AnyAsync(v => v.UserId == userId &&
                    v.ApprovalStatus == ApprovalStatus.Approved && !v.User!.IsSuspended);
        if (ok) context.Succeed(requirement);
    }
}
