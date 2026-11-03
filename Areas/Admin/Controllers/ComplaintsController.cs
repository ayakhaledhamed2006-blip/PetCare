namespace PetCare.Areas.Admin.Controllers;

public class ComplaintsController : AdminAreaController
{
    private readonly ISupportService _support;
    public ComplaintsController(ISupportService support) => _support = support;

    public async Task<IActionResult> Index(ComplaintStatus? status, int page = 1)
    {
        ViewBag.Status = status;
        return View(await _support.ListAllComplaintsAsync(status, page, 10));
    }

    public async Task<IActionResult> Details(int id)
    {
        var c = await _support.GetComplaintAsync(id, UserId, true);
        return c == null ? NotFound() : View(c);
    }

    [HttpPost]
    public async Task<IActionResult> Review(ComplaintReviewViewModel vm)
    {
        if (!ModelState.IsValid) { Failure("Check the form and try again."); return RedirectToAction(nameof(Details), new { id = vm.Id }); }
        var r = await _support.ReviewComplaintAsync(UserId, vm);
        if (r.Succeeded) Success("Complaint updated. The user was notified."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id = vm.Id });
    }
}
