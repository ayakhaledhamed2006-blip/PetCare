namespace PetCare.Controllers.Base;

public abstract class AppController : Controller
{
    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    protected string CurrentRole =>
        User.IsInRole(AppRoles.Admin) ? AppRoles.Admin :
        User.IsInRole(AppRoles.Veterinarian) ? AppRoles.Veterinarian : AppRoles.PetOwner;

    protected void Success(string message) => TempData["Success"] = message;
    protected void Failure(string message) => TempData["Error"] = message;

    protected IActionResult SafeRedirect(string? url, string fallbackAction = "Index") =>
        !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? LocalRedirect(url) : RedirectToAction(fallbackAction);
}

[Area("Owner"), Authorize(Roles = AppRoles.PetOwner)]
public abstract class OwnerAreaController : AppController { }

[Area("Vet"), Authorize(Policy = "ApprovedVet")]
public abstract class VetAreaController : AppController { }

[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public abstract class AdminAreaController : AppController { }
