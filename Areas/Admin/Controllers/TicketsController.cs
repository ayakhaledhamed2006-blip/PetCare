namespace PetCare.Areas.Admin.Controllers;

public class TicketsController : AdminAreaController
{
    private readonly ISupportService _support;
    public TicketsController(ISupportService support) => _support = support;

    public async Task<IActionResult> Index(TicketStatus? status, int page = 1)
    {
        ViewBag.Status = status;
        return View(await _support.ListAllTicketsAsync(status, page, 10));
    }

    public async Task<IActionResult> Details(int id)
    {
        var t = await _support.GetTicketAsync(id, UserId, true);
        return t == null ? NotFound() : View(t);
    }

    [HttpPost]
    public async Task<IActionResult> Reply(ReplyViewModel vm)
    {
        if (!ModelState.IsValid) { Failure("Write a message before sending."); return RedirectToAction(nameof(Details), new { id = vm.TicketId }); }
        var r = await _support.ReplyAsync(UserId, true, vm);
        if (r.Succeeded) Success("Reply sent."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id = vm.TicketId });
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, TicketStatus status)
    {
        var r = await _support.SetTicketStatusAsync(UserId, id, status);
        if (r.Succeeded) Success("Status updated."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id });
    }
}
