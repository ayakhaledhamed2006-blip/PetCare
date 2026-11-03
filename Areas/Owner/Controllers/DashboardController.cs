namespace PetCare.Areas.Owner.Controllers;

public class DashboardController : OwnerAreaController
{
    private readonly IPetService _pets;
    private readonly IReminderService _reminders;
    private readonly IAppointmentService _appointments;
    private readonly IContentService _content;
    private readonly UserManager<ApplicationUser> _users;

    public DashboardController(IPetService pets, IReminderService reminders, IAppointmentService appointments,
        IContentService content, UserManager<ApplicationUser> users)
    { _pets = pets; _reminders = reminders; _appointments = appointments; _content = content; _users = users; }

    public async Task<IActionResult> Index()
    {
        var user = await _users.GetUserAsync(User);
        var reminders = await _reminders.UpcomingAsync(UserId, 50);
        var now = DateTime.UtcNow;
        var appointments = (await _appointments.ListForOwnerAsync(UserId, null))
            .Where(a => a.ScheduledStartUtc >= now.AddHours(-1) &&
                        a.Status is AppointmentStatus.Approved or AppointmentStatus.Requested or AppointmentStatus.RescheduleProposed)
            .OrderBy(a => a.ScheduledStartUtc).Take(3).ToList();

        return View(new OwnerDashboardViewModel
        {
            Name = user?.FullName ?? "",
            Pets = await _pets.ListAsync(UserId, null, null, "name"),
            Reminders = reminders.Take(5).ToList(),
            ActiveReminderCount = reminders.Count,
            OverdueCount = reminders.Count(r => r.DueAtUtc < now),
            Appointments = appointments,
            Articles = await _content.PersonalizedForOwnerAsync(UserId, 3)
        });
    }
}
