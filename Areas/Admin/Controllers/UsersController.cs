namespace PetCare.Areas.Admin.Controllers;

public class UsersController : AdminAreaController
{
    private readonly IAdminService _admin;
    public UsersController(IAdminService admin) => _admin = admin;

    public async Task<IActionResult> Index(string? search, string? role, int page = 1)
    {
        ViewBag.Search = search; ViewBag.Role = role;
        return View(await _admin.ListUsersAsync(search, role, page, 12));
    }

    [HttpPost]
    public async Task<IActionResult> Suspend(ReasonViewModel vm)
    {
        if (!ModelState.IsValid) { Failure("Enter a reason to suspend an account."); return RedirectToAction(nameof(Index)); }
        var r = await _admin.SuspendAsync(UserId, vm.Id, vm.Reason);
        if (r.Succeeded) Success("Account suspended."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Unsuspend(string id)
    {
        var r = await _admin.UnsuspendAsync(UserId, id);
        if (r.Succeeded) Success("Account reinstated."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Verify(string id, bool verified)
    {
        var r = await _admin.SetVerifiedAsync(UserId, id, verified);
        if (r.Succeeded) Success(verified ? "User verified." : "Verification removed."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }
}
