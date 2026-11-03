namespace PetCare.Areas.Vet.Controllers;

public class RecordsController : VetAreaController
{
    private readonly IMedicalRecordService _records;
    public RecordsController(IMedicalRecordService records) => _records = records;

    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _records.GetAccessiblePetAsync(UserId, AppRoles.Veterinarian, petId);
        if (pet == null) return NotFound();
        return View("Form", new MedicalRecordFormViewModel { PetId = pet.Id, PetName = pet.Name, Mode = "Vet" });
    }

    [HttpPost]
    public async Task<IActionResult> Create(MedicalRecordFormViewModel vm)
    {
        var pet = await _records.GetAccessiblePetAsync(UserId, AppRoles.Veterinarian, vm.PetId);
        if (pet == null) return NotFound();
        vm.PetName = pet.Name; vm.Mode = "Vet";
        if (!ModelState.IsValid) return View("Form", vm);
        var r = await _records.CreateAsync(UserId, AppRoles.Veterinarian, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); return View("Form", vm); }
        Success("Medical record added. The owner was notified.");
        return RedirectToAction("Details", "Patients", new { id = vm.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var rec = await _records.GetAsync(id);
        if (rec == null || !await _records.CanViewRecordAsync(UserId, AppRoles.Veterinarian, rec)) return NotFound();
        return View(rec);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vm = await _records.GetFormAsync(UserId, AppRoles.Veterinarian, id);
        return vm == null ? NotFound() : View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, MedicalRecordFormViewModel vm)
    {
        vm.Id = id;
        var current = await _records.GetFormAsync(UserId, AppRoles.Veterinarian, id);
        if (current == null) return NotFound();
        vm.PetId = current.PetId; vm.PetName = current.PetName; vm.Mode = "Vet"; vm.ExistingAttachments = current.ExistingAttachments;
        if (!ModelState.IsValid) return View("Form", vm);
        var r = await _records.UpdateAsync(UserId, AppRoles.Veterinarian, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); return View("Form", vm); }
        Success("Medical record updated. The owner was notified.");
        return RedirectToAction("Details", "Patients", new { id = current.PetId });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAttachment(int id)
    {
        var r = await _records.DeleteAttachmentAsync(UserId, AppRoles.Veterinarian, id);
        if (!r.Succeeded) { Failure(r.Error!); return RedirectToAction("Index", "Patients"); }
        Success("Attachment removed.");
        return RedirectToAction(nameof(Edit), new { id = r.Value });
    }
}
