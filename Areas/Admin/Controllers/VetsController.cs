namespace PetCare.Areas.Admin.Controllers;

public class VetsController : AdminAreaController
{
    private readonly IVetService _vets;
    public VetsController(IVetService vets) => _vets = vets;

    public async Task<IActionResult> Index(ApprovalStatus? status, string? search, int page = 1)
    {
        ViewBag.Status = status; ViewBag.Search = search;
        return View(await _vets.ListAsync(status, search, page, 10));
    }

    public async Task<IActionResult> Details(int id)
    {
        var p = await _vets.GetAsync(id);
        if (p == null) return NotFound();
        ViewBag.Activity = await _vets.GetActivityAsync(id);
        return View(p);
    }

    [HttpPost]
    public async Task<IActionResult> Approve(int id)
    {
        var r = await _vets.ReviewAsync(UserId, id, true, null);
        if (r.Succeeded) Success("Application approved. The veterinarian was notified."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var r = await _vets.ReviewAsync(UserId, id, false, reason);
        if (r.Succeeded) Success("Application rejected. The veterinarian was notified."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Verify(int id, bool verified)
    {
        var r = await _vets.SetVerifiedAsync(UserId, id, verified);
        if (r.Succeeded) Success(verified ? "Profile verified." : "Verification removed."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id });
    }
}
