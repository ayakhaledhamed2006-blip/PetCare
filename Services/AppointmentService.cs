namespace PetCare.Services;

public class AppointmentService : IAppointmentService
{
    private static readonly AppointmentStatus[] Blocking = { AppointmentStatus.Requested, AppointmentStatus.Approved };
    private static readonly AppointmentStatus[] Open =
        { AppointmentStatus.Requested, AppointmentStatus.Approved, AppointmentStatus.RescheduleProposed };

    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notify;
    private readonly ISettingsService _settings;
    private readonly IAuditService _audit;

    public AppointmentService(ApplicationDbContext db, INotificationService notify, ISettingsService settings, IAuditService audit)
    { _db = db; _notify = notify; _settings = settings; _audit = audit; }

    private IQueryable<Appointment> Full() =>
        _db.Appointments.Include(a => a.Pet).Include(a => a.Owner).Include(a => a.VeterinarianProfile).ThenInclude(v => v!.User);

    public async Task<List<Appointment>> ListForOwnerAsync(string ownerId, AppointmentStatus? status)
    {
        var q = Full().AsNoTracking().Where(a => a.OwnerId == ownerId);
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        return await q.OrderByDescending(a => a.ScheduledStartUtc).ToListAsync();
    }

    public async Task<List<Appointment>> ListForVetAsync(string vetUserId, AppointmentStatus? status)
    {
        var q = Full().AsNoTracking().Where(a => a.VeterinarianProfile!.UserId == vetUserId);
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        return await q.OrderByDescending(a => a.ScheduledStartUtc).ToListAsync();
    }

    public async Task<Appointment?> GetForParticipantAsync(string userId, int id)
    {
        var a = await Full().FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return null;
        return a.OwnerId == userId || a.VeterinarianProfile!.UserId == userId ? a : null;
    }

    public async Task<ServiceResult<Appointment>> BookAsync(string ownerId, BookAppointmentViewModel vm)
    {
        if (!vm.PetId.HasValue || !vm.VeterinarianProfileId.HasValue || !vm.ScheduledLocal.HasValue)
            return ServiceResult<Appointment>.Fail("Fill in all the fields.");

        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == vm.PetId && p.OwnerId == ownerId && !p.IsDeleted);
        if (pet == null) return ServiceResult<Appointment>.Fail("Choose one of your pets.");

        var vet = await FindBookableVetAsync(vm.VeterinarianProfileId.Value);
        if (vet == null) return ServiceResult<Appointment>.Fail("This veterinarian is not available for booking.");

        var startUtc = AppTime.ToUtc(vm.ScheduledLocal.Value);
        var duration = await _settings.GetIntAsync(SettingKeys.SlotMinutes, 30);
        var timeError = await BookingWindowErrorAsync(startUtc) ?? await ValidateSlotAsync(vet.Id, startUtc, duration, 0);
        if (timeError != null) return ServiceResult<Appointment>.Fail(timeError);

        var appointment = new Appointment
        {
            PetId = pet.Id, OwnerId = ownerId, VeterinarianProfileId = vet.Id, ScheduledStartUtc = startUtc,
            DurationMinutes = duration, Reason = vm.Reason.Trim(), Status = AppointmentStatus.Requested
        };
        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();

        var ownerName = await _db.Users.Where(u => u.Id == ownerId).Select(u => u.FullName).FirstAsync();
        await _notify.NotifyAsync(vet.UserId, NotificationType.Appointment, "New appointment request",
            $"{ownerName} requested a consultation for {pet.Name} on {startUtc.ToLocalString()}.",
            $"/Vet/Appointments/Details/{appointment.Id}");
        await _audit.LogAsync(ownerId, "Appointment requested", nameof(Appointment), appointment.Id.ToString());
        return ServiceResult<Appointment>.Ok(appointment);
    }

    public async Task<ServiceResult> VetRespondAsync(string vetUserId, VetRespondViewModel vm)
    {
        var a = await Full().FirstOrDefaultAsync(x => x.Id == vm.Id);
        if (a == null || a.VeterinarianProfile!.UserId != vetUserId) return ServiceResult.Fail("Appointment not found.");
        var note = vm.Note?.Trim();
        return vm.Action switch
        {
            "approve" => await ApproveAsync(a, note),
            "reject" => await RejectAsync(a, note),
            "propose" => await ProposeAsync(a, vm.ProposedLocal, note),
            _ => ServiceResult.Fail("Unknown action.")
        };
    }

    private async Task<ServiceResult> ApproveAsync(Appointment a, string? note)
    {
        if (a.Status != AppointmentStatus.Requested) return ServiceResult.Fail("Only new requests can be approved.");
        var error = await ValidateSlotAsync(a.VeterinarianProfileId, a.ScheduledStartUtc, a.DurationMinutes, a.Id);
        if (error != null) return ServiceResult.Fail(error);

        a.Status = AppointmentStatus.Approved; a.VetNotes = note;
        await Save(a);
        await NotifyOwnerAsync(a, "Appointment approved",
            $"Dr. {VetName(a)} approved the consultation for {a.Pet!.Name} on {a.ScheduledStartUtc.ToLocalString()}.");
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult> RejectAsync(Appointment a, string? note)
    {
        if (a.Status != AppointmentStatus.Requested) return ServiceResult.Fail("Only new requests can be rejected.");

        a.Status = AppointmentStatus.Rejected; a.VetNotes = note;
        await Save(a);
        await NotifyOwnerAsync(a, "Appointment declined",
            $"Dr. {VetName(a)} could not accept the request for {a.Pet!.Name}." + (note != null ? $" Note: {note}" : ""));
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult> ProposeAsync(Appointment a, DateTime? proposedLocal, string? note)
    {
        if (a.Status != AppointmentStatus.Requested && a.Status != AppointmentStatus.Approved)
            return ServiceResult.Fail("You can only propose a new time for a request or an approved appointment.");
        if (!proposedLocal.HasValue) return ServiceResult.Fail("Choose the new date and time.");
        var proposed = AppTime.ToUtc(proposedLocal.Value);
        if (proposed <= DateTime.UtcNow.AddHours(1)) return ServiceResult.Fail("The new time must be in the future.");
        var error = await ValidateSlotAsync(a.VeterinarianProfileId, proposed, a.DurationMinutes, a.Id);
        if (error != null) return ServiceResult.Fail(error);

        a.ProposedStartUtc = proposed; a.Status = AppointmentStatus.RescheduleProposed; a.VetNotes = note;
        await Save(a);
        await NotifyOwnerAsync(a, "New time proposed",
            $"Dr. {VetName(a)} proposed {proposed.ToLocalString()} for {a.Pet!.Name}'s consultation. Please accept or decline.");
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> OwnerRespondToProposalAsync(string ownerId, int id, bool accept)
    {
        var a = await Full().FirstOrDefaultAsync(x => x.Id == id && x.OwnerId == ownerId);
        if (a == null || a.Status != AppointmentStatus.RescheduleProposed || !a.ProposedStartUtc.HasValue)
            return ServiceResult.Fail("There is no proposal to answer.");

        var vetLink = $"/Vet/Appointments/Details/{a.Id}";
        if (accept)
        {
            var err = await ValidateSlotAsync(a.VeterinarianProfileId, a.ProposedStartUtc.Value, a.DurationMinutes, a.Id);
            if (err != null) return ServiceResult.Fail(err);
            a.ScheduledStartUtc = a.ProposedStartUtc.Value; a.ProposedStartUtc = null; a.Status = AppointmentStatus.Approved;
            await Save(a);
            await _notify.NotifyAsync(a.VeterinarianProfile!.UserId, NotificationType.Appointment, "New time accepted",
                $"{a.Owner!.FullName} accepted {a.ScheduledStartUtc.ToLocalString()} for {a.Pet!.Name}.", vetLink);
        }
        else
        {
            a.ProposedStartUtc = null; a.Status = AppointmentStatus.Cancelled;
            await Save(a);
            await _notify.NotifyAsync(a.VeterinarianProfile!.UserId, NotificationType.Appointment, "New time declined",
                $"{a.Owner!.FullName} declined the proposed time for {a.Pet!.Name}. The appointment was cancelled.", vetLink);
        }
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelAsync(string userId, int id, string? reason)
    {
        var a = await GetForParticipantAsync(userId, id);
        if (a == null) return ServiceResult.Fail("Appointment not found.");
        if (!Open.Contains(a.Status)) return ServiceResult.Fail("This appointment can no longer be cancelled.");

        bool byOwner = a.OwnerId == userId;
        a.Status = AppointmentStatus.Cancelled; a.ProposedStartUtc = null;
        if (!string.IsNullOrWhiteSpace(reason)) a.VetNotes = reason.Trim();
        await Save(a);

        var (target, link, who) = byOwner
            ? (a.VeterinarianProfile!.UserId, $"/Vet/Appointments/Details/{a.Id}", a.Owner!.FullName)
            : (a.OwnerId, $"/Owner/Appointments/Details/{a.Id}", "Dr. " + a.VeterinarianProfile!.User!.FullName);
        await _notify.NotifyAsync(target, NotificationType.Appointment, "Appointment cancelled",
            $"{who} cancelled the consultation for {a.Pet!.Name} on {a.ScheduledStartUtc.ToLocalString()}.", link);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CompleteAsync(string vetUserId, int id, string? notes)
    {
        var a = await Full().FirstOrDefaultAsync(x => x.Id == id);
        if (a == null || a.VeterinarianProfile!.UserId != vetUserId) return ServiceResult.Fail("Appointment not found.");
        if (a.Status != AppointmentStatus.Approved) return ServiceResult.Fail("Only approved appointments can be completed.");
        if (a.ScheduledStartUtc > DateTime.UtcNow) return ServiceResult.Fail("This appointment has not started yet. You can complete it after its start time.");
        a.Status = AppointmentStatus.Completed;
        if (!string.IsNullOrWhiteSpace(notes)) a.VetNotes = notes.Trim();
        await Save(a);
        await _notify.NotifyAsync(a.OwnerId, NotificationType.Appointment, "Consultation completed",
            $"Dr. {a.VeterinarianProfile.User!.FullName} completed the consultation for {a.Pet!.Name}. Advice is available in the appointment.",
            $"/Owner/Appointments/Details/{a.Id}");
        return ServiceResult.Ok();
    }

    // ---- helpers ----
    private async Task Save(Appointment a) { a.UpdatedAtUtc = DateTime.UtcNow; await _db.SaveChangesAsync(); }

    private static string VetName(Appointment a) => a.VeterinarianProfile!.User!.FullName;

    private Task NotifyOwnerAsync(Appointment a, string title, string message) =>
        _notify.NotifyAsync(a.OwnerId, NotificationType.Appointment, title, message, $"/Owner/Appointments/Details/{a.Id}");

    private Task<VeterinarianProfile?> FindBookableVetAsync(int vetProfileId) =>
        _db.VeterinarianProfiles.Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == vetProfileId && v.ApprovalStatus == ApprovalStatus.Approved && !v.User!.IsSuspended);

    /// <summary>A booking must respect the minimum lead time and cannot be more than 120 days ahead.</summary>
    private async Task<string?> BookingWindowErrorAsync(DateTime startUtc)
    {
        var minLead = await _settings.GetIntAsync(SettingKeys.MinLeadHours, 2);
        if (startUtc < DateTime.UtcNow.AddHours(minLead)) return $"Appointments must be booked at least {minLead} hour(s) ahead.";
        if (startUtc > DateTime.UtcNow.AddDays(120)) return "You can book up to 120 days ahead.";
        return null;
    }

    /// <summary>Checks the vet's weekly hours (when set) and that no other request/appointment overlaps.</summary>
    private async Task<string?> ValidateSlotAsync(int vetProfileId, DateTime startUtc, int duration, int excludeId)
    {
        var endUtc = startUtc.AddMinutes(duration);
        var hours = await _db.VetAvailabilities.AsNoTracking().Where(h => h.VeterinarianProfileId == vetProfileId).ToListAsync();
        if (hours.Count > 0 && !hours.Any(h => Covers(h, AppTime.ToLocal(startUtc), duration)))
            return "The veterinarian does not work at that time. Choose a time inside their weekly hours.";

        var nearby = await _db.Appointments.AsNoTracking()
            .Where(a => a.VeterinarianProfileId == vetProfileId && a.Id != excludeId && Blocking.Contains(a.Status)
                        && a.ScheduledStartUtc > startUtc.AddDays(-1) && a.ScheduledStartUtc < startUtc.AddDays(1))
            .ToListAsync();
        if (nearby.Any(a => a.ScheduledStartUtc < endUtc && a.ScheduledEndUtc > startUtc))
            return "That time is already taken. Choose another slot.";
        return null;
    }

    private static bool Covers(VetAvailability h, DateTime localStart, int duration)
    {
        var localEnd = localStart.AddMinutes(duration);
        return h.DayOfWeek == localStart.DayOfWeek && localEnd.Date == localStart.Date &&
               h.StartTime <= localStart.TimeOfDay && h.EndTime >= localEnd.TimeOfDay;
    }
}
