using Microsoft.AspNetCore.Mvc.Rendering;

namespace PetCare.Areas.Owner.Controllers;

public class AppointmentsController : OwnerAreaController
{
    private readonly IAppointmentService _appointments;
    private readonly IVetService _vets;
    private readonly IPetService _pets;

    public AppointmentsController(IAppointmentService appointments, IVetService vets, IPetService pets)
    { _appointments = appointments; _vets = vets; _pets = pets; }

    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        ViewBag.Status = status;
        return View(await _appointments.ListForOwnerAsync(UserId, status));
    }

    /// <summary>Directory of approved veterinarians (use case PC-07, steps 1-3).</summary>
    public async Task<IActionResult> Vets(string? search)
    {
        ViewBag.Search = search;
        return View(await _vets.ListApprovedAsync(search));
    }

    [HttpGet]
    public async Task<IActionResult> Book(int? vetId, int? petId)
    {
        var vm = new BookAppointmentViewModel { VeterinarianProfileId = vetId, PetId = petId, ScheduledLocal = AppTime.NowLocal.Date.AddDays(1).AddHours(10) };
        await Load(vm);
        if (vm.Vets.Count == 0) { Failure("No veterinarians are available right now."); return RedirectToAction(nameof(Vets)); }
        if (vm.Pets.Count == 0) { Failure("Add a pet before booking a consultation."); return RedirectToAction("Create", "Pets"); }
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Book(BookAppointmentViewModel vm)
    {
        if (!ModelState.IsValid) { await Load(vm); return View(vm); }
        var r = await _appointments.BookAsync(UserId, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); await Load(vm); return View(vm); }
        Success("Consultation request sent. The veterinarian will respond soon.");
        return RedirectToAction(nameof(Details), new { id = r.Value!.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var a = await _appointments.GetForParticipantAsync(UserId, id);
        if (a == null || a.OwnerId != UserId) return NotFound();
        return View(a);
    }

    [HttpPost]
    public async Task<IActionResult> Respond(int id, bool accept)
    {
        var r = await _appointments.OwnerRespondToProposalAsync(UserId, id, accept);
        if (r.Succeeded) Success(accept ? "New time accepted." : "Proposal declined. The appointment was cancelled."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        var r = await _appointments.CancelAsync(UserId, id, reason);
        if (r.Succeeded) Success("Appointment cancelled."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task Load(BookAppointmentViewModel vm)
    {
        vm.Pets = (await _pets.ListAsync(UserId, null, null, "name")).Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToList();
        var vets = await _vets.ListApprovedAsync(null);
        vm.Vets = vets.Select(v => new SelectListItem($"Dr. {v.User!.FullName} - {v.Specialization}", v.Id.ToString())).ToList();
        ViewBag.VetProfiles = vets;
    }
}
