namespace PetCare.Areas.Owner.Controllers;

public class MedicalRecordsController : OwnerAreaController
{
    private readonly IMedicalRecordService _records;
    public MedicalRecordsController(IMedicalRecordService records) => _records = records;

    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _records.GetAccessiblePetAsync(UserId, AppRoles.PetOwner, petId);
        if (pet == null) return NotFound();
        return View("Form", new MedicalRecordFormViewModel { PetId = pet.Id, PetName = pet.Name, Mode = "Owner" });
    }

    [HttpPost]
    public async Task<IActionResult> Create(MedicalRecordFormViewModel vm)
    {
        var pet = await _records.GetAccessiblePetAsync(UserId, AppRoles.PetOwner, vm.PetId);
        if (pet == null) return NotFound();
        vm.PetName = pet.Name; vm.Mode = "Owner";
        if (!ModelState.IsValid) return View("Form", vm);
        var r = await _records.CreateAsync(UserId, AppRoles.PetOwner, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); return View("Form", vm); }
        Success("Medical record added.");
        return RedirectToAction(nameof(Details), new { id = r.Value!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var rec = await _records.GetAsync(id);
        if (rec == null || !await _records.CanViewRecordAsync(UserId, AppRoles.PetOwner, rec)) return NotFound();
        return View(rec);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vm = await _records.GetFormAsync(UserId, AppRoles.PetOwner, id);
        return vm == null ? NotFound() : View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, MedicalRecordFormViewModel vm)
    {
        vm.Id = id;
        var current = await _records.GetFormAsync(UserId, AppRoles.PetOwner, id);
        if (current == null) return NotFound();
        vm.PetId = current.PetId; vm.PetName = current.PetName; vm.Mode = "Owner"; vm.ExistingAttachments = current.ExistingAttachments;
        if (!ModelState.IsValid) return View("Form", vm);
        var r = await _records.UpdateAsync(UserId, AppRoles.PetOwner, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); return View("Form", vm); }
        Success("Medical record updated.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await _records.DeleteAsync(UserId, id);
        if (!r.Succeeded) { Failure(r.Error!); return RedirectToAction("Index", "Pets"); }
        Success("Medical record deleted.");
        return RedirectToAction("Details", "Pets", new { id = r.Value });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAttachment(int id)
    {
        var r = await _records.DeleteAttachmentAsync(UserId, AppRoles.PetOwner, id);
        if (!r.Succeeded) { Failure(r.Error!); return RedirectToAction("Index", "Pets"); }
        Success("Attachment removed.");
        return RedirectToAction(nameof(Edit), new { id = r.Value });
    }
}
