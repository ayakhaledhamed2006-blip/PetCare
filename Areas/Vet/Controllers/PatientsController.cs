namespace PetCare.Areas.Vet.Controllers;

/// <summary>Pets the veterinarian may see: only pets with an approved or completed appointment with this vet.</summary>
public class PatientsController : VetAreaController
{
    private readonly IPetService _pets;
    private readonly IMedicalRecordService _records;

    public PatientsController(IPetService pets, IMedicalRecordService records) { _pets = pets; _records = records; }

    public async Task<IActionResult> Index(string? search)
    {
        ViewBag.Search = search;
        return View(await _pets.ListPatientsAsync(UserId, search));
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _records.GetAccessiblePetAsync(UserId, AppRoles.Veterinarian, id);
        if (pet == null) return NotFound();
        return View(new PetDetailsViewModel { Pet = pet, Records = await _records.ListForPetAsync(id) });
    }
}
