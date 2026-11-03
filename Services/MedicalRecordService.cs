namespace PetCare.Services;

public class MedicalRecordService : IMedicalRecordService
{
    private const int MaxAttachmentsPerRecord = 5;
    private readonly ApplicationDbContext _db;
    private readonly IFileStorage _storage;
    private readonly INotificationService _notify;
    private readonly ISettingsService _settings;
    private readonly IAuditService _audit;

    public MedicalRecordService(ApplicationDbContext db, IFileStorage storage, INotificationService notify,
        ISettingsService settings, IAuditService audit)
    { _db = db; _storage = storage; _notify = notify; _settings = settings; _audit = audit; }

    public async Task<bool> CanAccessPetAsync(string userId, string role, int petId)
    {
        if (role == AppRoles.PetOwner)
            return await _db.Pets.AnyAsync(p => p.Id == petId && p.OwnerId == userId && !p.IsDeleted);
        if (role == AppRoles.Veterinarian)
        {
            var allowed = new[] { AppointmentStatus.Approved, AppointmentStatus.Completed };
            return await _db.Appointments.AnyAsync(a => a.PetId == petId && !a.Pet!.IsDeleted &&
                a.VeterinarianProfile!.UserId == userId && allowed.Contains(a.Status));
        }
        return false; // Admins do not read private medical data.
    }

    public async Task<Pet?> GetAccessiblePetAsync(string userId, string role, int petId)
    {
        if (!await CanAccessPetAsync(userId, role, petId)) return null;
        return await _db.Pets.AsNoTracking().Include(p => p.Owner).FirstOrDefaultAsync(p => p.Id == petId && !p.IsDeleted);
    }

    public Task<List<MedicalRecord>> ListForPetAsync(int petId) =>
        _db.MedicalRecords.AsNoTracking().Include(m => m.Attachments).Include(m => m.CreatedBy)
            .Where(m => m.PetId == petId).OrderByDescending(m => m.RecordDate).ThenByDescending(m => m.Id).ToListAsync();

    public Task<MedicalRecord?> GetAsync(int id) =>
        _db.MedicalRecords.Include(m => m.Attachments).Include(m => m.CreatedBy).Include(m => m.Pet)
            .FirstOrDefaultAsync(m => m.Id == id);

    public Task<bool> CanViewRecordAsync(string userId, string role, MedicalRecord record) =>
        CanAccessPetAsync(userId, role, record.PetId);

    public bool CanModifyRecord(string userId, string role, MedicalRecord record) =>
        role == AppRoles.PetOwner ? record.Pet?.OwnerId == userId
        : role == AppRoles.Veterinarian && record.CreatedByUserId == userId;

    public async Task<MedicalRecordFormViewModel?> GetFormAsync(string userId, string role, int id)
    {
        var r = await GetAsync(id);
        if (r == null || !await CanViewRecordAsync(userId, role, r) || !CanModifyRecord(userId, role, r)) return null;
        return new MedicalRecordFormViewModel
        {
            Id = r.Id, PetId = r.PetId, PetName = r.Pet!.Name, Type = r.Type, Title = r.Title, Diagnosis = r.Diagnosis,
            Treatment = r.Treatment, Medication = r.Medication, Notes = r.Notes, RecordDate = r.RecordDate,
            NextDueDate = r.NextDueDate, ExistingAttachments = r.Attachments.ToList(),
            Mode = role == AppRoles.Veterinarian ? "Vet" : "Owner"
        };
    }

    public async Task<ServiceResult<MedicalRecord>> CreateAsync(string userId, string role, MedicalRecordFormViewModel vm)
    {
        var pet = await GetAccessiblePetAsync(userId, role, vm.PetId);
        if (pet == null) return ServiceResult<MedicalRecord>.Fail("You do not have access to this pet.");
        var invalid = Validate(vm);
        if (invalid != null) return ServiceResult<MedicalRecord>.Fail(invalid);

        var files = await SaveFilesAsync(vm.Files, 0);
        if (!files.Succeeded) return ServiceResult<MedicalRecord>.Fail(files.Error!);

        var record = new MedicalRecord
        {
            PetId = pet.Id, Type = vm.Type, Title = vm.Title.Trim(), Diagnosis = vm.Diagnosis?.Trim(), Treatment = vm.Treatment?.Trim(),
            Medication = vm.Medication?.Trim(), Notes = vm.Notes?.Trim(), RecordDate = vm.RecordDate!.Value.Date,
            NextDueDate = vm.NextDueDate?.Date, CreatedByUserId = userId
        };
        foreach (var f in files.Value!) record.Attachments.Add(ToAttachment(f));
        _db.MedicalRecords.Add(record);

        if (vm.CreateReminder && vm.NextDueDate.HasValue)
            await AddReminderAsync(pet.Id, vm);

        await _db.SaveChangesAsync();

        var who = await _db.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstAsync();
        await _notify.NotifyAsync(pet.OwnerId, NotificationType.MedicalRecord, "Medical record added",
            $"{who} added \"{record.Title}\" to {pet.Name}'s medical history.", $"/Owner/MedicalRecords/Details/{record.Id}");
        return ServiceResult<MedicalRecord>.Ok(record);
    }

    public async Task<ServiceResult> UpdateAsync(string userId, string role, MedicalRecordFormViewModel vm)
    {
        var record = await GetAsync(vm.Id);
        if (record == null || !await CanViewRecordAsync(userId, role, record) || !CanModifyRecord(userId, role, record))
            return ServiceResult.Fail("You cannot change this record.");
        var invalid = Validate(vm);
        if (invalid != null) return ServiceResult.Fail(invalid);

        var files = await SaveFilesAsync(vm.Files, record.Attachments.Count);
        if (!files.Succeeded) return ServiceResult.Fail(files.Error!);

        record.Type = vm.Type; record.Title = vm.Title.Trim(); record.Diagnosis = vm.Diagnosis?.Trim();
        record.Treatment = vm.Treatment?.Trim(); record.Medication = vm.Medication?.Trim(); record.Notes = vm.Notes?.Trim();
        record.RecordDate = vm.RecordDate!.Value.Date; record.NextDueDate = vm.NextDueDate?.Date;
        record.UpdatedAtUtc = DateTime.UtcNow;
        foreach (var f in files.Value!) record.Attachments.Add(ToAttachment(f));

        if (vm.CreateReminder && vm.NextDueDate.HasValue) await AddReminderAsync(record.PetId, vm);
        await _db.SaveChangesAsync();

        var who = await _db.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstAsync();
        await _notify.NotifyAsync(record.Pet!.OwnerId, NotificationType.MedicalRecord, "Medical record updated",
            $"{who} updated \"{record.Title}\" for {record.Pet.Name}.", $"/Owner/MedicalRecords/Details/{record.Id}");
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<int>> DeleteAsync(string ownerId, int id)
    {
        var record = await GetAsync(id);
        if (record == null || record.Pet == null || record.Pet.OwnerId != ownerId) return ServiceResult<int>.Fail("Record not found.");
        foreach (var a in record.Attachments) _storage.Delete(a.StoredPath);
        var petId = record.PetId;
        _db.MedicalRecords.Remove(record);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(ownerId, "Medical record deleted", nameof(MedicalRecord), id.ToString());
        return ServiceResult<int>.Ok(petId);
    }

    public async Task<ServiceResult<int>> DeleteAttachmentAsync(string userId, string role, int attachmentId)
    {
        var att = await _db.MedicalAttachments.Include(a => a.MedicalRecord).ThenInclude(m => m!.Pet)
            .FirstOrDefaultAsync(a => a.Id == attachmentId);
        if (att?.MedicalRecord == null || !CanModifyRecord(userId, role, att.MedicalRecord))
            return ServiceResult<int>.Fail("You cannot change this attachment.");
        var recordId = att.MedicalRecordId;
        _storage.Delete(att.StoredPath);
        _db.MedicalAttachments.Remove(att);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Ok(recordId);
    }

    // ---- helpers ----
    private static string? Validate(MedicalRecordFormViewModel vm)
    {
        if (!vm.RecordDate.HasValue) return "Enter the record date.";
        if (vm.RecordDate.Value.Date > DateTime.Today) return "The record date cannot be in the future.";
        if (vm.NextDueDate.HasValue && vm.NextDueDate.Value.Date < vm.RecordDate.Value.Date)
            return "The next due date must be on or after the record date.";
        return null;
    }

    private async Task<ServiceResult<List<StoredFile>>> SaveFilesAsync(List<IFormFile>? files, int existingCount)
    {
        var list = (files ?? new()).Where(f => f is { Length: > 0 }).ToList();
        if (existingCount + list.Count > MaxAttachmentsPerRecord)
            return ServiceResult<List<StoredFile>>.Fail($"A record can have at most {MaxAttachmentsPerRecord} attachments.");
        var saved = new List<StoredFile>();
        foreach (var f in list)
        {
            var r = await _storage.SaveAsync(f, "records", UploadKind.Document);
            if (!r.Succeeded)
            {
                foreach (var s in saved) _storage.Delete(s.Path);
                return ServiceResult<List<StoredFile>>.Fail(r.Error!);
            }
            saved.Add(r.Value!);
        }
        return ServiceResult<List<StoredFile>>.Ok(saved);
    }

    private static MedicalAttachment ToAttachment(StoredFile f) => new()
    { StoredPath = f.Path, OriginalName = f.OriginalName, ContentType = f.ContentType, SizeBytes = f.Size };

    private async Task AddReminderAsync(int petId, MedicalRecordFormViewModel vm)
    {
        var due = AppTime.ToUtc(vm.NextDueDate!.Value.Date.AddHours(9));
        if (due <= DateTime.UtcNow) return;
        var lead = await _settings.GetIntAsync(SettingKeys.ReminderLeadMinutes, 60);
        var category = vm.Type switch
        {
            RecordType.Vaccination => ReminderCategory.Vaccination,
            RecordType.Medication or RecordType.Treatment => ReminderCategory.Medication,
            _ => ReminderCategory.Checkup
        };
        _db.CareReminders.Add(new CareReminder
        {
            PetId = petId, Category = category, Title = $"{vm.Title.Trim()} - next due", DueAtUtc = due,
            NotifyBeforeMinutes = lead, NotifyAtUtc = due.AddMinutes(-lead), Recurrence = Recurrence.None
        });
    }
}
