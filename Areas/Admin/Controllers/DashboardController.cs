namespace PetCare.Areas.Admin.Controllers;

public class DashboardController : AdminAreaController
{
    private readonly IAdminService _admin;
    public DashboardController(IAdminService admin) => _admin = admin;
    public async Task<IActionResult> Index() => View(await _admin.GetDashboardAsync());
}
