namespace PetCare.Areas.Admin.Controllers;

public class SettingsController : AdminAreaController
{
    private readonly IAdminService _admin;
    private readonly ISettingsService _settings;
    public SettingsController(IAdminService admin, ISettingsService settings) { _admin = admin; _settings = settings; }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var all = await _settings.GetAllAsync();
        return View(new SettingsViewModel
        {
            Items = SettingKeys.Defaults.Keys.Select(k => new SettingItem { Key = k, Value = all.GetValueOrDefault(k, "") }).ToList()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Index(SettingsViewModel vm)
    {
        var r = await _admin.SaveSettingsAsync(UserId, vm);
        if (!r.Succeeded) { ModelState.AddModelError("", r.Error!); return View(vm); }
        Success("Settings saved.");
        return RedirectToAction(nameof(Index));
    }
}
