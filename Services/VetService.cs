namespace PetCare.Services;

public class VetService : IVetService
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorage _storage;
    private readonly INotificationService _notify;
    private readonly IAuditService _audit;

    public VetService(ApplicationDbContext db, IFileStorage storage, INotificationService notify, IAuditService audit)
    { _db = db; _storage = storage; _notify = notify; _audit = audit; }

    public Task<VeterinarianProfile?> GetByUserAsync(string userId) =>
        _db.VeterinarianProfiles.Include(v => v.User).Include(v => v.Availabilities).FirstOrDefaultAsync(v => v.UserId == userId);

    public Task<VeterinarianProfile?> GetAsync(int id) =>
        _db.VeterinarianProfiles.Include(v => v.User).Include(v => v.Availabilities).FirstOrDefaultAsync(v => v.Id == id);

    public async Task<ServiceResult> ApplyAsync(ApplicationUser user, RegisterVetViewModel vm)
    {
        var docs = await SaveDocsAsync(vm.CvFile!, vm.CertificateFile!, vm.IdCardFile!);
        if (!docs.Succeeded) return ServiceResult.Fail(docs.Error!);
        var (cv, cert, id) = docs.Value;

        var profile = new VeterinarianProfile
        {
            UserId = user.Id, Specialization = vm.Specialization.Trim(), ClinicName = vm.ClinicName?.Trim(), Bio = vm.Bio?.Trim(),
            YearsExperience = vm.YearsExperience, CvPath = cv, CertificatePath = cert, IdCardPath = id,
            ApprovalStatus = ApprovalStatus.Pending
        };
        _db.VeterinarianProfiles.Add(profile);
        await _db.SaveChangesAsync();

        await _notify.NotifyAdminsAsync(NotificationType.VetApproval, "New veterinarian application",
            $"{user.FullName} applied as a veterinarian ({profile.Specialization}).", $"/Admin/Vets/Details/{profile.Id}");
        await _audit.LogAsync(user.Id, "Veterinarian applied", nameof(VeterinarianProfile), profile.Id.ToString());
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ResubmitAsync(string userId, ResubmitViewModel vm)
    {
        var profile = await GetByUserAsync(userId);
        if (profile == null || profile.ApprovalStatus != ApprovalStatus.Rejected)
            return ServiceResult.Fail("Only rejected applications can be resubmitted.");

        var docs = await SaveDocsAsync(vm.CvFile!, vm.CertificateFile!, vm.IdCardFile!);
        if (!docs.Succeeded) return ServiceResult.Fail(docs.Error!);

        _storage.Delete(profile.CvPath); _storage.Delete(profile.CertificatePath); _storage.Delete(profile.IdCardPath);
        (profile.CvPath, profile.CertificatePath, profile.IdCardPath) = docs.Value;
        profile.ApprovalStatus = ApprovalStatus.Pending; profile.RejectionReason = null;
        profile.IsVerified = false; profile.SubmittedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _notify.NotifyAdminsAsync(NotificationType.VetApproval, "Veterinarian application resubmitted",
            $"{profile.User!.FullName} resubmitted their application.", $"/Admin/Vets/Details/{profile.Id}");
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateProfileAsync(string userId, VetProfileViewModel vm)
    {
        var p = await _db.VeterinarianProfiles.FirstOrDefaultAsync(v => v.UserId == userId);
        if (p == null) return ServiceResult.Fail("Profile not found.");
        p.Specialization = vm.Specialization.Trim(); p.ClinicName = vm.ClinicName?.Trim();
        p.YearsExperience = vm.YearsExperience; p.Bio = vm.Bio?.Trim();
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> AddAvailabilityAsync(string userId, DayOfWeek day, string start, string end)
    {
        var p = await _db.VeterinarianProfiles.Include(v => v.Availabilities).FirstOrDefaultAsync(v => v.UserId == userId);
        if (p == null) return ServiceResult.Fail("Profile not found.");
        if (!TimeSpan.TryParse(start, out var s) || !TimeSpan.TryParse(end, out var e)) return ServiceResult.Fail("Enter valid times.");
        if (e <= s) return ServiceResult.Fail("The end time must be after the start time.");
        if (p.Availabilities.Any(a => a.DayOfWeek == day && a.StartTime < e && a.EndTime > s))
            return ServiceResult.Fail("These hours overlap with hours you already added for that day.");
        _db.VetAvailabilities.Add(new VetAvailability { VeterinarianProfileId = p.Id, DayOfWeek = day, StartTime = s, EndTime = e });
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RemoveAvailabilityAsync(string userId, int id)
    {
        var a = await _db.VetAvailabilities.Include(x => x.VeterinarianProfile)
            .FirstOrDefaultAsync(x => x.Id == id && x.VeterinarianProfile!.UserId == userId);
        if (a == null) return ServiceResult.Fail("Not found.");
        _db.VetAvailabilities.Remove(a);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public Task<List<VeterinarianProfile>> ListApprovedAsync(string? search)
    {
        var q = _db.VeterinarianProfiles.AsNoTracking().Include(v => v.User).Include(v => v.Availabilities)
            .Where(v => v.ApprovalStatus == ApprovalStatus.Approved && !v.User!.IsSuspended);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(v => v.User!.FullName.Contains(s) || v.Specialization.Contains(s) || (v.ClinicName != null && v.ClinicName.Contains(s)));
        }
        return q.OrderByDescending(v => v.IsVerified).ThenBy(v => v.User!.FullName).ToListAsync();
    }

    public async Task<PagedResult<VeterinarianProfile>> ListAsync(ApprovalStatus? status, string? search, int page, int pageSize)
    {
        page = Math.Max(1, page);
        var q = _db.VeterinarianProfiles.AsNoTracking().Include(v => v.User).AsQueryable();
        if (status.HasValue) q = q.Where(v => v.ApprovalStatus == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(v => v.User!.FullName.Contains(s) || v.User.Email!.Contains(s) || v.Specialization.Contains(s));
        }
        var total = await q.CountAsync();
        var items = await q.OrderBy(v => v.ApprovalStatus).ThenByDescending(v => v.SubmittedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<VeterinarianProfile> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }

    public async Task<ServiceResult> ReviewAsync(string adminId, int profileId, bool approve, string? reason)
    {
        var p = await GetAsync(profileId);
        if (p == null) return ServiceResult.Fail("Application not found.");
        if (!approve && string.IsNullOrWhiteSpace(reason)) return ServiceResult.Fail("Enter a reason for the rejection.");

        p.ApprovalStatus = approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        p.RejectionReason = approve ? null : reason!.Trim();
        p.ReviewedAtUtc = DateTime.UtcNow; p.ReviewedByUserId = adminId;
        if (!approve) p.IsVerified = false;
        await _db.SaveChangesAsync();

        await NotifyReviewResultAsync(p, approve);
        await _audit.LogAsync(adminId, approve ? "Veterinarian approved" : "Veterinarian rejected", nameof(VeterinarianProfile), p.Id.ToString(), p.RejectionReason);
        return ServiceResult.Ok();
    }

    private Task NotifyReviewResultAsync(VeterinarianProfile p, bool approved) => approved
        ? _notify.NotifyAsync(p.UserId, NotificationType.VetApproval, "Your application was approved",
            "Welcome to PetCare. You can now receive appointment requests and set your weekly hours.", "/Vet/Dashboard")
        : _notify.NotifyAsync(p.UserId, NotificationType.VetApproval, "Your application was rejected",
            $"Reason: {p.RejectionReason}. You can update your documents and resubmit.", "/Account/PendingApproval");

    public async Task<ServiceResult> SetVerifiedAsync(string adminId, int profileId, bool verified)
    {
        var p = await GetAsync(profileId);
        if (p == null) return ServiceResult.Fail("Profile not found.");
        if (verified)
        {
            if (p.ApprovalStatus != ApprovalStatus.Approved) return ServiceResult.Fail("Approve the application before verifying the profile.");
            if (string.IsNullOrWhiteSpace(p.CvPath) || string.IsNullOrWhiteSpace(p.CertificatePath) ||
                string.IsNullOrWhiteSpace(p.IdCardPath) || string.IsNullOrWhiteSpace(p.Specialization))
                return ServiceResult.Fail("The profile is incomplete, so it cannot be verified.");
        }
        p.IsVerified = verified;
        await _db.SaveChangesAsync();
        if (verified)
            await _notify.NotifyAsync(p.UserId, NotificationType.VetApproval, "Profile verified",
                "Your credentials were verified. A verified badge now appears on your profile.", "/Vet/Profile");
        await _audit.LogAsync(adminId, verified ? "Veterinarian verified" : "Verification removed", nameof(VeterinarianProfile), p.Id.ToString());
        return ServiceResult.Ok();
    }

    public async Task<VetActivity> GetActivityAsync(int profileId)
    {
        var p = await _db.VeterinarianProfiles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == profileId);
        if (p == null) return new VetActivity(0, 0, 0, 0, 0);
        var appts = _db.Appointments.Where(a => a.VeterinarianProfileId == profileId);
        return new VetActivity(
            await appts.CountAsync(),
            await appts.CountAsync(a => a.Status == AppointmentStatus.Completed),
            await appts.CountAsync(a => a.Status == AppointmentStatus.Cancelled || a.Status == AppointmentStatus.Rejected),
            await _db.MedicalRecords.CountAsync(m => m.CreatedByUserId == p.UserId),
            await _db.ConsultationMessages.CountAsync(m => m.SenderId == p.UserId));
    }

    private async Task<ServiceResult<(string, string, string)>> SaveDocsAsync(IFormFile cv, IFormFile cert, IFormFile idCard)
    {
        var saved = new List<string>();
        var paths = new List<string>();
        foreach (var f in new[] { cv, cert, idCard })
        {
            var r = await _storage.SaveAsync(f, "vetdocs", UploadKind.Document);
            if (!r.Succeeded)
            {
                foreach (var s in saved) _storage.Delete(s);
                return ServiceResult<(string, string, string)>.Fail(r.Error!);
            }
            saved.Add(r.Value!.Path); paths.Add(r.Value.Path);
        }
        return ServiceResult<(string, string, string)>.Ok((paths[0], paths[1], paths[2]));
    }
}
