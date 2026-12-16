namespace PetCare.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorage _storage;
    private readonly INotificationService _notify;
    private readonly IAuditService _audit;

    public PetService(ApplicationDbContext db, IFileStorage storage, INotificationService notify, IAuditService audit)
    { _db = db; _storage = storage; _notify = notify; _audit = audit; }

    public async Task<List<Pet>> ListAsync(string ownerId, string? search, PetSpecies? species, string? sort)
    {
        var q = _db.Pets.AsNoTracking().Where(p => p.OwnerId == ownerId && !p.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(p => p.Name.Contains(s) || p.Breed.Contains(s));
        }
        if (species.HasValue) q = q.Where(p => p.Species == species.Value);
        q = sort switch
        {
            "youngest" => q.OrderByDescending(p => p.DateOfBirth),
            "oldest" => q.OrderBy(p => p.DateOfBirth),
            "newest" => q.OrderByDescending(p => p.CreatedAtUtc),
            _ => q.OrderBy(p => p.Name)
        };
        return await q.ToListAsync();
    }

    public Task<Pet?> GetOwnedAsync(string ownerId, int id) =>
        _db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId && !p.IsDeleted);

    public async Task<ServiceResult<Pet>> CreateAsync(string ownerId, PetFormViewModel vm)
    {
        if (AgeHelper.BirthDateError(vm.DateOfBirth) is { } dobError) return ServiceResult<Pet>.Fail(dobError);
        var pet = new Pet
        {
            OwnerId = ownerId, Name = vm.Name.Trim(), Species = vm.Species, Gender = vm.Gender,
            Breed = vm.Breed.Trim(), DateOfBirth = vm.DateOfBirth!.Value.Date, HealthStatus = vm.HealthStatus?.Trim()
        };
        if (vm.Photo is { Length: > 0 })
        {
            var saved = await _storage.SaveAsync(vm.Photo, "pets", UploadKind.Image);
            if (!saved.Succeeded) return ServiceResult<Pet>.Fail(saved.Error!);
            pet.PhotoPath = saved.Value!.Path;
        }
        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(ownerId, "Pet added", nameof(Pet), pet.Id.ToString());
        return ServiceResult<Pet>.Ok(pet);
    }

    public async Task<ServiceResult> UpdateAsync(string ownerId, PetFormViewModel vm)
    {
        var pet = await GetOwnedAsync(ownerId, vm.Id);
        if (pet == null) return ServiceResult.Fail("Pet not found.");
        if (AgeHelper.BirthDateError(vm.DateOfBirth) is { } dobError) return ServiceResult.Fail(dobError);

        string? newPhoto = null;
        if (vm.Photo is { Length: > 0 })
        {
            var saved = await _storage.SaveAsync(vm.Photo, "pets", UploadKind.Image);
            if (!saved.Succeeded) return ServiceResult.Fail(saved.Error!);
            newPhoto = saved.Value!.Path;
        }

        pet.Name = vm.Name.Trim(); pet.Species = vm.Species; pet.Gender = vm.Gender;
        pet.Breed = vm.Breed.Trim(); pet.DateOfBirth = vm.DateOfBirth!.Value.Date; pet.HealthStatus = vm.HealthStatus?.Trim();

        if (newPhoto != null) { _storage.Delete(pet.PhotoPath); pet.PhotoPath = newPhoto; }
        else if (vm.RemovePhoto) { _storage.Delete(pet.PhotoPath); pet.PhotoPath = null; }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    /// <summary>Soft delete: the pet disappears everywhere, its reminders and upcoming appointments are
    /// cancelled and its private files are purged. Appointment history stays for the veterinarian.</summary>
    public async Task<ServiceResult> DeleteAsync(string ownerId, int id)
    {
        var pet = await GetOwnedAsync(ownerId, id);
        if (pet == null) return ServiceResult.Fail("Pet not found.");

        foreach (var r in await _db.CareReminders.Where(r => r.PetId == id && r.Status == ReminderStatus.Active).ToListAsync())
            r.Status = ReminderStatus.Cancelled;

        var open = new[] { AppointmentStatus.Requested, AppointmentStatus.Approved, AppointmentStatus.RescheduleProposed };
        var appointments = await _db.Appointments.Include(a => a.VeterinarianProfile)
            .Where(a => a.PetId == id && open.Contains(a.Status)).ToListAsync();
        foreach (var a in appointments)
        {
            a.Status = AppointmentStatus.Cancelled; a.UpdatedAtUtc = DateTime.UtcNow;
            a.VetNotes = "Cancelled automatically because the pet profile was removed.";
            await _notify.NotifyAsync(a.VeterinarianProfile!.UserId, NotificationType.Appointment,
                "Appointment cancelled", $"The appointment for {pet.Name} on {a.ScheduledStartUtc.ToLocalString()} was cancelled because the owner removed the pet.",
                $"/Vet/Appointments/Details/{a.Id}");
        }

        var records = await _db.MedicalRecords.Include(m => m.Attachments).Where(m => m.PetId == id).ToListAsync();
        foreach (var rec in records)
            foreach (var att in rec.Attachments) _storage.Delete(att.StoredPath);
        _db.MedicalRecords.RemoveRange(records);

        _storage.Delete(pet.PhotoPath);
        pet.PhotoPath = null;
        pet.IsDeleted = true;
        await _db.SaveChangesAsync();
        await _audit.LogAsync(ownerId, "Pet deleted", nameof(Pet), id.ToString());
        return ServiceResult.Ok();
    }

    public async Task<List<Pet>> ListPatientsAsync(string vetUserId, string? search)
    {
        var allowed = new[] { AppointmentStatus.Approved, AppointmentStatus.Completed };
        var q = _db.Pets.AsNoTracking().Include(p => p.Owner)
            .Where(p => !p.IsDeleted && p.Appointments.Any(a => a.VeterinarianProfile!.UserId == vetUserId && allowed.Contains(a.Status)));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(p => p.Name.Contains(s) || p.Breed.Contains(s) || p.Owner!.FullName.Contains(s));
        }
        return await q.OrderBy(p => p.Name).ToListAsync();
    }
}
