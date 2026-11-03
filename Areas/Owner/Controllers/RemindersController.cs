using Microsoft.AspNetCore.Mvc.Rendering;

namespace PetCare.Areas.Owner.Controllers;

public class RemindersController : OwnerAreaController
{
    private readonly IReminderService _reminders;
    private readonly IPetService _pets;
    private readonly ISettingsService _settings;

    public RemindersController(IReminderService reminders, IPetService pets, ISettingsService settings)
    { _reminders = reminders; _pets = pets; _settings = settings; }

    public async Task<IActionResult> Index(ReminderStatus? status, int? petId, ReminderCategory? category)
    {
        // Active by default, so the page shows what still needs attention.
        if (!status.HasValue && Request.Query["status"].Count == 0) status = ReminderStatus.Active;
        ViewBag.Status = status; ViewBag.PetId = petId; ViewBag.Category = category;
        ViewBag.Pets = (await _pets.ListAsync(UserId, null, null, "name")).Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToList();
        return View(await _reminders.ListAsync(UserId, status, petId, category));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId, ReminderCategory? category)
    {
        var vm = new ReminderFormViewModel
        {
            PetId = petId, Category = category ?? ReminderCategory.Vaccination,
            DueAtLocal = AppTime.NowLocal.Date.AddDays(1).AddHours(9),
            NotifyBeforeMinutes = await _settings.GetIntAsync(SettingKeys.ReminderLeadMinutes, 60)
        };
        await LoadPets(vm);
        if (vm.Pets.Count == 0) { Failure("Add a pet before creating a reminder."); return RedirectToAction("Create", "Pets"); }
        return View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ReminderFormViewModel vm)
    {
        if (!ModelState.IsValid) { await LoadPets(vm); return View("Form", vm); }
        var r = await _reminders.CreateAsync(UserId, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); await LoadPets(vm); return View("Form", vm); }
        Success("Reminder created. We will notify you before it is due.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await _reminders.GetAsync(UserId, id);
        if (r == null || r.Status != ReminderStatus.Active) return NotFound();
        var vm = new ReminderFormViewModel
        {
            Id = r.Id, PetId = r.PetId, Category = r.Category, Title = r.Title, Notes = r.Notes,
            DueAtLocal = AppTime.ToLocal(r.DueAtUtc), NotifyBeforeMinutes = r.NotifyBeforeMinutes, Recurrence = r.Recurrence
        };
        await LoadPets(vm);
        return View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ReminderFormViewModel vm)
    {
        vm.Id = id;
        if (!ModelState.IsValid) { await LoadPets(vm); return View("Form", vm); }
        var r = await _reminders.UpdateAsync(UserId, vm);
        if (!r.Succeeded)
        {
            if (r.Error == "Reminder not found.") return NotFound();
            ModelState.AddModelError("", r.Error!); await LoadPets(vm); return View("Form", vm);
        }
        Success("Reminder updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id, string? returnUrl)
    {
        var r = await _reminders.CompleteAsync(UserId, id);
        if (r.Succeeded) Success("Marked as done."); else Failure(r.Error!);
        return SafeRedirect(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var r = await _reminders.CancelAsync(UserId, id);
        if (r.Succeeded) Success("Reminder cancelled."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await _reminders.DeleteAsync(UserId, id);
        if (r.Succeeded) Success("Reminder deleted."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadPets(ReminderFormViewModel vm) =>
        vm.Pets = (await _pets.ListAsync(UserId, null, null, "name")).Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToList();
}
