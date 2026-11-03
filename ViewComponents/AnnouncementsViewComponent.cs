using Microsoft.AspNetCore.Mvc;

namespace PetCare.ViewComponents;

public class AnnouncementBanner
{
    public List<Announcement> Items { get; set; } = new();
    public string Maintenance { get; set; } = "";
}

/// <summary>Shows active announcements for the signed-in user's role and the admin maintenance notice.</summary>
public class AnnouncementsViewComponent : ViewComponent
{
    private readonly IAdminService _admin;
    private readonly ISettingsService _settings;
    public AnnouncementsViewComponent(IAdminService admin, ISettingsService settings) { _admin = admin; _settings = settings; }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var user = UserClaimsPrincipal;
        var role = user.IsInRole(AppRoles.Admin) ? AppRoles.Admin : user.IsInRole(AppRoles.Veterinarian) ? AppRoles.Veterinarian : AppRoles.PetOwner;
        return View(new AnnouncementBanner
        {
            Items = await _admin.ActiveAnnouncementsAsync(role),
            Maintenance = await _settings.GetAsync(SettingKeys.MaintenanceBanner)
        });
    }
}
