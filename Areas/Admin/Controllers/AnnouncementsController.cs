namespace PetCare.Areas.Admin.Controllers;

public class AnnouncementsController : AdminAreaController
{
    private readonly IAdminService _admin;
    public AnnouncementsController(IAdminService admin) => _admin = admin;

    public async Task<IActionResult> Index()
    {
        ViewBag.Form = new AnnouncementFormViewModel();
        return View(await _admin.ListAnnouncementsAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Create(AnnouncementFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Form = vm;
            return View("Index", await _admin.ListAnnouncementsAsync());
        }
        var r = await _admin.CreateAnnouncementAsync(UserId, vm);
        if (!r.Succeeded)
        {
            ModelState.AddModelError("", r.Error!);
            ViewBag.Form = vm;
            return View("Index", await _admin.ListAnnouncementsAsync());
        }
        Success("Announcement sent to the selected users.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await _admin.DeleteAnnouncementAsync(UserId, id);
        if (r.Succeeded) Success("Announcement removed."); else Failure(r.Error!);
        return RedirectToAction(nameof(Index));
    }
}
