namespace PetCare.Services;

public static class ReminderMath
{
    public static readonly int[] AllowedLeadMinutes = { 0, 15, 30, 60, 120, 720, 1440, 2880 };

    public static DateTime Next(DateTime dueUtc, Recurrence r) => r switch
    {
        Recurrence.Daily => dueUtc.AddDays(1),
        Recurrence.Weekly => dueUtc.AddDays(7),
        Recurrence.Monthly => dueUtc.AddMonths(1),
        Recurrence.Yearly => dueUtc.AddYears(1),
        _ => dueUtc
    };

    /// <summary>Moves a recurring reminder forward until its due time is in the future.</summary>
    public static void AdvanceRecurring(CareReminder r, DateTime now)
    {
        if (r.Recurrence == Recurrence.None) return;
        var due = r.DueAtUtc;
        int guard = 0;
        do { due = Next(due, r.Recurrence); } while (due <= now && ++guard < 1000);
        r.DueAtUtc = due;
        r.NotifyAtUtc = due.AddMinutes(-r.NotifyBeforeMinutes);
        r.NotificationSent = false;
        r.NotificationSentAtUtc = null;
    }
}

public class ReminderService : IReminderService
{
    private readonly ApplicationDbContext _db;
    public ReminderService(ApplicationDbContext db) => _db = db;

    private IQueryable<CareReminder> OwnedQuery(string ownerId) =>
        _db.CareReminders.Include(r => r.Pet).Where(r => r.Pet!.OwnerId == ownerId && !r.Pet.IsDeleted);

    public async Task<List<CareReminder>> ListAsync(string ownerId, ReminderStatus? status, int? petId, ReminderCategory? category)
    {
        var q = OwnedQuery(ownerId).AsNoTracking();
        if (status.HasValue) q = q.Where(r => r.Status == status.Value);
        if (petId.HasValue) q = q.Where(r => r.PetId == petId.Value);
        if (category.HasValue) q = q.Where(r => r.Category == category.Value);
        return await q.OrderBy(r => r.Status).ThenBy(r => r.DueAtUtc).ToListAsync();
    }

    public Task<List<CareReminder>> UpcomingAsync(string ownerId, int take) =>
        OwnedQuery(ownerId).AsNoTracking().Where(r => r.Status == ReminderStatus.Active)
            .OrderBy(r => r.DueAtUtc).Take(take).ToListAsync();

    public Task<CareReminder?> GetAsync(string ownerId, int id) =>
        OwnedQuery(ownerId).FirstOrDefaultAsync(r => r.Id == id);

    public async Task<ServiceResult> CreateAsync(string ownerId, ReminderFormViewModel vm)
    {
        if (!vm.PetId.HasValue || !await _db.Pets.AnyAsync(p => p.Id == vm.PetId && p.OwnerId == ownerId && !p.IsDeleted))
            return ServiceResult.Fail("Choose one of your pets.");
        if (!vm.DueAtLocal.HasValue) return ServiceResult.Fail("Choose the due date and time.");
        var due = AppTime.ToUtc(vm.DueAtLocal.Value);
        if (due <= DateTime.UtcNow) return ServiceResult.Fail("The due date must be in the future.");

        var lead = ReminderMath.AllowedLeadMinutes.Contains(vm.NotifyBeforeMinutes) ? vm.NotifyBeforeMinutes : 60;
        _db.CareReminders.Add(new CareReminder
        {
            PetId = vm.PetId.Value, Category = vm.Category, Title = vm.Title.Trim(), Notes = vm.Notes?.Trim(),
            DueAtUtc = due, NotifyBeforeMinutes = lead, NotifyAtUtc = due.AddMinutes(-lead), Recurrence = vm.Recurrence
        });
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateAsync(string ownerId, ReminderFormViewModel vm)
    {
        var r = await GetAsync(ownerId, vm.Id);
        if (r == null) return ServiceResult.Fail("Reminder not found.");
        if (r.Status != ReminderStatus.Active) return ServiceResult.Fail("Only active reminders can be edited.");
        if (!vm.PetId.HasValue || !await _db.Pets.AnyAsync(p => p.Id == vm.PetId && p.OwnerId == ownerId && !p.IsDeleted))
            return ServiceResult.Fail("Choose one of your pets.");
        if (!vm.DueAtLocal.HasValue) return ServiceResult.Fail("Choose the due date and time.");

        var due = AppTime.ToUtc(vm.DueAtLocal.Value);
        var lead = ReminderMath.AllowedLeadMinutes.Contains(vm.NotifyBeforeMinutes) ? vm.NotifyBeforeMinutes : 60;
        bool timeChanged = due != r.DueAtUtc || lead != r.NotifyBeforeMinutes;
        if (timeChanged && due <= DateTime.UtcNow) return ServiceResult.Fail("The due date must be in the future.");

        r.PetId = vm.PetId.Value; r.Category = vm.Category; r.Title = vm.Title.Trim(); r.Notes = vm.Notes?.Trim();
        r.Recurrence = vm.Recurrence;
        if (timeChanged)
        {
            r.DueAtUtc = due; r.NotifyBeforeMinutes = lead; r.NotifyAtUtc = due.AddMinutes(-lead);
            r.NotificationSent = false; r.NotificationSentAtUtc = null; // new schedule => new notification
        }
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CompleteAsync(string ownerId, int id)
    {
        var r = await GetAsync(ownerId, id);
        if (r == null || r.Status != ReminderStatus.Active) return ServiceResult.Fail("Reminder not found.");
        r.CompletedAtUtc = DateTime.UtcNow;
        if (r.Recurrence == Recurrence.None) r.Status = ReminderStatus.Completed;
        else ReminderMath.AdvanceRecurring(r, DateTime.UtcNow); // recurring: roll to the next occurrence
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelAsync(string ownerId, int id)
    {
        var r = await GetAsync(ownerId, id);
        if (r == null || r.Status != ReminderStatus.Active) return ServiceResult.Fail("Reminder not found.");
        r.Status = ReminderStatus.Cancelled;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(string ownerId, int id)
    {
        var r = await GetAsync(ownerId, id);
        if (r == null) return ServiceResult.Fail("Reminder not found.");
        _db.CareReminders.Remove(r);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}

public class ReminderProcessor : IReminderProcessor
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notify;
    private readonly ILogger<ReminderProcessor> _logger;

    public ReminderProcessor(ApplicationDbContext db, INotificationService notify, ILogger<ReminderProcessor> logger)
    { _db = db; _notify = notify; _logger = logger; }

    public async Task<int> ProcessDueAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        int created = 0;

        // 1) Care reminders whose notification time has arrived.
        var due = await _db.CareReminders.Include(r => r.Pet)
            .Where(r => r.Status == ReminderStatus.Active && !r.NotificationSent && r.NotifyAtUtc <= now && !r.Pet!.IsDeleted)
            .OrderBy(r => r.NotifyAtUtc).Take(200).ToListAsync(ct);

        foreach (var r in due)
        {
            // DedupeKey includes the due time, so each occurrence notifies exactly once - even after a restart.
            var key = $"reminder:{r.Id}:{r.DueAtUtc.Ticks}";
            var overdue = r.DueAtUtc <= now;
            var when = overdue ? "is now due" : $"is due {r.DueAtUtc.ToLocalString()}";
            if (await _notify.NotifyAsync(r.Pet!.OwnerId, NotificationType.Reminder, $"{r.Category.Pretty()} reminder",
                    $"{r.Title} for {r.Pet.Name} {when}.", "/Owner/Reminders", key))
                created++;
            r.NotificationSent = true;
            r.NotificationSentAtUtc = now;
        }

        // 2) Recurring reminders that already passed: roll them to the next occurrence.
        var passed = await _db.CareReminders
            .Where(r => r.Status == ReminderStatus.Active && r.Recurrence != Recurrence.None && r.NotificationSent && r.DueAtUtc <= now)
            .Take(200).ToListAsync(ct);
        foreach (var r in passed) ReminderMath.AdvanceRecurring(r, now);

        // 3) Approved appointments starting within 24 hours (one notification per person per appointment time).
        var soon = now.AddHours(24);
        var appointments = await _db.Appointments.Include(a => a.Pet).Include(a => a.VeterinarianProfile)
            .Where(a => a.Status == AppointmentStatus.Approved && a.ScheduledStartUtc > now && a.ScheduledStartUtc <= soon)
            .ToListAsync(ct);
        foreach (var a in appointments)
        {
            var text = $"Consultation for {a.Pet!.Name} starts {a.ScheduledStartUtc.ToLocalString()}.";
            if (await _notify.NotifyAsync(a.OwnerId, NotificationType.Reminder, "Appointment coming up", text,
                    $"/Owner/Appointments/Details/{a.Id}", $"appt-soon:{a.Id}:{a.ScheduledStartUtc.Ticks}:owner")) created++;
            if (await _notify.NotifyAsync(a.VeterinarianProfile!.UserId, NotificationType.Reminder, "Appointment coming up", text,
                    $"/Vet/Appointments/Details/{a.Id}", $"appt-soon:{a.Id}:{a.ScheduledStartUtc.Ticks}:vet")) created++;
        }

        await _db.SaveChangesAsync(ct);
        if (created > 0) _logger.LogInformation("Reminder processor created {Count} notification(s)", created);
        return created;
    }
}
