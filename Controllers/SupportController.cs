namespace PetCare.Controllers;

/// <summary>Support tickets and complaints for pet owners and veterinarians.</summary>
[Authorize(Roles = AppRoles.PetOwner + "," + AppRoles.Veterinarian)]
public class SupportController : AppController
{
    private readonly ISupportService _support;
    private readonly IVetService _vets;
    public SupportController(ISupportService support, IVetService vets) { _support = support; _vets = vets; }

    public async Task<IActionResult> Index() => View(new SupportIndexViewModel
    {
        Tickets = await _support.ListTicketsAsync(UserId),
        Complaints = await _support.ListMyComplaintsAsync(UserId)
    });

    [HttpGet] public IActionResult NewTicket() => View(new TicketFormViewModel());

    [HttpPost]
    public async Task<IActionResult> NewTicket(TicketFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var r = await _support.CreateTicketAsync(UserId, vm);
        Success("Support ticket created. We will reply here.");
        return RedirectToAction(nameof(Ticket), new { id = r.Value!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Ticket(int id)
    {
        var t = await _support.GetTicketAsync(id, UserId, false);
        return t == null ? NotFound() : View(t);
    }

    [HttpPost]
    public async Task<IActionResult> Reply(ReplyViewModel vm)
    {
        if (!ModelState.IsValid) { Failure("Write a message before sending."); return RedirectToAction(nameof(Ticket), new { id = vm.TicketId }); }
        var r = await _support.ReplyAsync(UserId, false, vm);
        if (r.Succeeded) Success("Reply sent."); else Failure(r.Error!);
        return RedirectToAction(nameof(Ticket), new { id = vm.TicketId });
    }

    [HttpGet]
    public async Task<IActionResult> NewComplaint()
    {
        await LoadVets();
        return View(new ComplaintFormViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> NewComplaint(ComplaintFormViewModel vm)
    {
        if (!ModelState.IsValid) { await LoadVets(); return View(vm); }
        var r = await _support.CreateComplaintAsync(UserId, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); await LoadVets(); return View(vm); }
        Success("Complaint submitted. An administrator will review it.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Complaint(int id)
    {
        var c = await _support.GetComplaintAsync(id, UserId, false);
        return c == null ? NotFound() : View(c);
    }

    private async Task LoadVets() =>
        ViewBag.Vets = (await _vets.ListApprovedAsync(null)).Where(v => v.UserId != UserId)
            .Select(v => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem("Dr. " + v.User!.FullName, v.UserId)).ToList();
}
