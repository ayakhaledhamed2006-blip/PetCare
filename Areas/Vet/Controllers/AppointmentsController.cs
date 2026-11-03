namespace PetCare.Areas.Vet.Controllers;

public class AppointmentsController : VetAreaController
{
    private readonly IAppointmentService _appointments;
    public AppointmentsController(IAppointmentService appointments) => _appointments = appointments;

    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        ViewBag.Status = status;
        return View(await _appointments.ListForVetAsync(UserId, status));
    }

    public async Task<IActionResult> Details(int id)
    {
        var a = await _appointments.GetForParticipantAsync(UserId, id);
        if (a == null || a.VeterinarianProfile!.UserId != UserId) return NotFound();
        return View(a);
    }

    [HttpPost]
    public async Task<IActionResult> Respond(VetRespondViewModel vm)
    {
        var r = await _appointments.VetRespondAsync(UserId, vm);
        if (r.Succeeded) Success(vm.Action switch { "approve" => "Appointment approved.", "reject" => "Request declined.", _ => "New time proposed to the owner." });
        else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id = vm.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id, string? notes)
    {
        var r = await _appointments.CompleteAsync(UserId, id, notes);
        if (r.Succeeded) Success("Consultation marked as completed."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        var r = await _appointments.CancelAsync(UserId, id, reason);
        if (r.Succeeded) Success("Appointment cancelled."); else Failure(r.Error!);
        return RedirectToAction(nameof(Details), new { id });
    }
}
