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

    /// <summary>The next monthly or yearly date. It keeps the original day, or uses the last day of a shorter month.</summary>
    public static DateTime Next(DateTime dueUtc, Recurrence r, int originalDay)
    {
        if (r != Recurrence.Monthly && r != Recurrence.Yearly) return Next(dueUtc, r);
        var local = AppTime.ToLocal(dueUtc);
        var target = r == Recurrence.Monthly ? local.AddMonths(1) : local.AddYears(1);
        var day = Math.Min(originalDay, DateTime.DaysInMonth(target.Year, target.Month));
        return AppTime.ToUtc(new DateTime(target.Year, target.Month, day).Add(local.TimeOfDay));
    }

    /// <summary>Moves a recurring reminder forward until its due time is in the future.</summary>
    public static void AdvanceRecurring(CareReminder r, DateTime now)
    {
        if (r.Recurrence == Recurrence.None) return;
        var due = r.DueAtUtc;
        var originalDay = r.RecurrenceDay ??= AppTime.ToLocal(due).Day;
        int guard = 0;
        do { due = Next(due, r.Recurrence, originalDay); } while (due <= now && ++guard < 1000);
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
        var formError = await FormErrorAsync(ownerId, vm);
        if (formError != null) return ServiceResult.Fail(formError);
        var due = AppTime.ToUtc(vm.DueAtLocal!.Value);
        if (due <= DateTime.UtcNow) return ServiceResult.Fail("The due date must be in the future.");

        var lead = LeadMinutes(vm);
        _db.CareReminders.Add(new CareReminder
        {
            PetId = vm.PetId!.Value, Category = vm.Category, Title = vm.Title.Trim(), Notes = vm.Notes?.Trim(),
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
        var formError = await FormErrorAsync(ownerId, vm);
        if (formError != null) return ServiceResult.Fail(formError);

        var due = AppTime.ToUtc(vm.DueAtLocal!.Value);
        var lead = LeadMinutes(vm);
        bool timeChanged = due != r.DueAtUtc || lead != r.NotifyBeforeMinutes;
        if (timeChanged && due <= DateTime.UtcNow) return ServiceResult.Fail("The due date must be in the future.");

        // A new date or a new repeat type starts again from the new day.
        if (StartsNewCycle(r, vm)) r.RecurrenceDay = null;

        r.PetId = vm.PetId!.Value; r.Category = vm.Category; r.Title = vm.Title.Trim(); r.Notes = vm.Notes?.Trim();
        r.Recurrence = vm.Recurrence;
        if (timeChanged) Reschedule(r, due, lead);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<string?> FormErrorAsync(string ownerId, ReminderFormViewModel vm)
    {
        if (!vm.PetId.HasValue || !await _db.Pets.AnyAsync(p => p.Id == vm.PetId && p.OwnerId == ownerId && !p.IsDeleted))
            return "Choose one of your pets.";
        return vm.DueAtLocal.HasValue ? null : "Choose the due date and time.";
    }

    private static int LeadMinutes(ReminderFormViewModel vm) =>
        ReminderMath.AllowedLeadMinutes.Contains(vm.NotifyBeforeMinutes) ? vm.NotifyBeforeMinutes : 60;

    private static bool StartsNewCycle(CareReminder r, ReminderFormViewModel vm) =>
        vm.Recurrence != r.Recurrence || vm.DueAtLocal!.Value.Date != AppTime.ToLocal(r.DueAtUtc).Date;

    private static void Reschedule(CareReminder r, DateTime dueUtc, int lead)
    {
        r.DueAtUtc = dueUtc; r.NotifyBeforeMinutes = lead; r.NotifyAtUtc = dueUtc.AddMinutes(-lead);
        r.NotificationSent = false; r.NotificationSentAtUtc = null; // new schedule => new notification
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
        int created = await NotifyDueRemindersAsync(now, ct);
        await RollPassedRemindersAsync(now, ct);
        created += await NotifySoonAppointmentsAsync(now, ct);

        await _db.SaveChangesAsync(ct);
        if (created > 0) _logger.LogInformation("Reminder processor created {Count} notification(s)", created);
        return created;
    }

    // 1) Care reminders whose notification time has arrived.
    private async Task<int> NotifyDueRemindersAsync(DateTime now, CancellationToken ct)
    {
        int created = 0;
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
        return created;
    }

    // 2) Recurring reminders that already passed: roll them to the next occurrence.
    private async Task RollPassedRemindersAsync(DateTime now, CancellationToken ct)
    {
        var passed = await _db.CareReminders
            .Where(r => r.Status == ReminderStatus.Active && r.Recurrence != Recurrence.None && r.NotificationSent && r.DueAtUtc <= now)
            .Take(200).ToListAsync(ct);
        foreach (var r in passed) ReminderMath.AdvanceRecurring(r, now);
    }

    // 3) Approved appointments starting within 24 hours (one notification per person per appointment time).
    private async Task<int> NotifySoonAppointmentsAsync(DateTime now, CancellationToken ct)
    {
        int created = 0;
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
        return created;
    }
}
