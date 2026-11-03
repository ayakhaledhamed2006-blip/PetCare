namespace PetCare.Areas.Admin.Controllers;

public class AuditController : AdminAreaController
{
    private readonly IAdminService _admin;
    public AuditController(IAdminService admin) => _admin = admin;

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        ViewBag.Search = search;
        return View(await _admin.ListAuditAsync(search, page, 20));
    }
}
