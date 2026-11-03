namespace PetCare.Areas.Vet.Controllers;

public class DashboardController : VetAreaController
{
    private readonly IAppointmentService _appointments;
    private readonly IVetService _vets;
    private readonly IChatService _chat;
    private readonly IPetService _pets;

    public DashboardController(IAppointmentService appointments, IVetService vets, IChatService chat, IPetService pets)
    { _appointments = appointments; _vets = vets; _chat = chat; _pets = pets; }

    public async Task<IActionResult> Index()
    {
        var profile = await _vets.GetByUserAsync(UserId);
        var all = await _appointments.ListForVetAsync(UserId, null);
        var now = DateTime.UtcNow;
        var todayLocal = AppTime.NowLocal.Date;

        return View(new VetDashboardViewModel
        {
            Name = profile?.User?.FullName ?? "",
            IsVerified = profile?.IsVerified ?? false,
            PendingRequests = all.Count(a => a.Status == AppointmentStatus.Requested),
            TodayCount = all.Count(a => a.Status == AppointmentStatus.Approved && AppTime.ToLocal(a.ScheduledStartUtc).Date == todayLocal),
            PatientCount = (await _pets.ListPatientsAsync(UserId, null)).Count,
            UnreadMessages = await _chat.UnreadForVetAsync(UserId),
            Requests = all.Where(a => a.Status == AppointmentStatus.Requested).OrderBy(a => a.ScheduledStartUtc).Take(5).ToList(),
            Upcoming = all.Where(a => a.Status == AppointmentStatus.Approved && a.ScheduledStartUtc >= now.AddHours(-1))
                .OrderBy(a => a.ScheduledStartUtc).Take(5).ToList()
        });
    }
}
