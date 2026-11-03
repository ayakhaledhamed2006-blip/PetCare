namespace PetCare.Areas.Owner.Controllers;

public class PetsController : OwnerAreaController
{
    private readonly IPetService _pets;
    private readonly IMedicalRecordService _records;
    private readonly ApplicationDbContext _db;

    public PetsController(IPetService pets, IMedicalRecordService records, ApplicationDbContext db)
    { _pets = pets; _records = records; _db = db; }

    public async Task<IActionResult> Index(string? search, PetSpecies? species, string? sort)
    {
        ViewBag.Search = search; ViewBag.Species = species; ViewBag.Sort = sort;
        return View(await _pets.ListAsync(UserId, search, species, sort));
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _pets.GetOwnedAsync(UserId, id);
        if (pet == null) return NotFound();
        var now = DateTime.UtcNow;
        return View(new PetDetailsViewModel
        {
            Pet = pet,
            Records = await _records.ListForPetAsync(id),
            Reminders = await _db.CareReminders.AsNoTracking()
                .Where(r => r.PetId == id && r.Status == ReminderStatus.Active).OrderBy(r => r.DueAtUtc).Take(6).ToListAsync(),
            Appointments = await _db.Appointments.AsNoTracking().Include(a => a.VeterinarianProfile).ThenInclude(v => v!.User)
                .Where(a => a.PetId == id).OrderByDescending(a => a.ScheduledStartUtc).Take(5).ToListAsync()
        });
    }

    [HttpGet] public IActionResult Create() => View("Form", new PetFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(PetFormViewModel vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        var r = await _pets.CreateAsync(UserId, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); return View("Form", vm); }
        Success("Pet added successfully!");
        return RedirectToAction(nameof(Details), new { id = r.Value!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await _pets.GetOwnedAsync(UserId, id);
        if (p == null) return NotFound();
        return View("Form", new PetFormViewModel
        {
            Id = p.Id, Name = p.Name, Species = p.Species, Gender = p.Gender, Breed = p.Breed,
            DateOfBirth = p.DateOfBirth, HealthStatus = p.HealthStatus, ExistingPhotoPath = p.PhotoPath
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, PetFormViewModel vm)
    {
        vm.Id = id; // never trust the posted id over the route
        if (!ModelState.IsValid)
        {
            vm.ExistingPhotoPath = (await _pets.GetOwnedAsync(UserId, id))?.PhotoPath;
            return View("Form", vm);
        }
        var r = await _pets.UpdateAsync(UserId, vm);
        if (!r.Succeeded)
        {
            if (r.Error == "Pet not found.") return NotFound();
            ModelState.AddModelError("", r.Error!);
            vm.ExistingPhotoPath = (await _pets.GetOwnedAsync(UserId, id))?.PhotoPath;
            return View("Form", vm);
        }
        Success("Pet profile updated successfully!");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await _pets.DeleteAsync(UserId, id);
        if (r.Succeeded) Success("Pet deleted successfully."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }
}
