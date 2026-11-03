namespace PetCare.Areas.Vet.Controllers;

public class ProfileController : VetAreaController
{
    private readonly IVetService _vets;
    public ProfileController(IVetService vets) => _vets = vets;

    public async Task<IActionResult> Index()
    {
        var p = await _vets.GetByUserAsync(UserId);
        return p == null ? NotFound() : View(p);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var p = await _vets.GetByUserAsync(UserId);
        if (p == null) return NotFound();
        return View(new VetProfileViewModel { Specialization = p.Specialization, ClinicName = p.ClinicName, Bio = p.Bio, YearsExperience = p.YearsExperience });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(VetProfileViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var r = await _vets.UpdateProfileAsync(UserId, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); return View(vm); }
        Success("Profile updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> AddHours(AvailabilityViewModel vm)
    {
        var r = await _vets.AddAvailabilityAsync(UserId, vm.Day, vm.Start, vm.End);
        if (r.Succeeded) Success("Working hours added."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveHours(int id)
    {
        var r = await _vets.RemoveAvailabilityAsync(UserId, id);
        if (r.Succeeded) Success("Working hours removed."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }
}
