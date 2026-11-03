namespace PetCare.Controllers;

/// <summary>Private files are stored outside wwwroot and only served here, after an ownership check.</summary>
[Authorize]
public class FilesController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorage _storage;
    private readonly IMedicalRecordService _records;

    public FilesController(ApplicationDbContext db, IFileStorage storage, IMedicalRecordService records)
    { _db = db; _storage = storage; _records = records; }

    [HttpGet]
    public async Task<IActionResult> Pet(int id)
    {
        var pet = await _db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (pet == null || !await _records.CanAccessPetAsync(UserId, CurrentRole, id)) return NotFound();
        if (string.IsNullOrEmpty(pet.PhotoPath)) return Redirect($"~/images/pet-{pet.Species.ToString().ToLower()}.svg");
        return Serve(pet.PhotoPath, null);
    }

    [HttpGet]
    public async Task<IActionResult> Attachment(int id)
    {
        var att = await _db.MedicalAttachments.AsNoTracking().Include(a => a.MedicalRecord)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (att?.MedicalRecord == null || !await _records.CanAccessPetAsync(UserId, CurrentRole, att.MedicalRecord.PetId)) return NotFound();
        return Serve(att.StoredPath, att.OriginalName);
    }

    [HttpGet]
    public async Task<IActionResult> VetDoc(int id, string kind)
    {
        var p = await _db.VeterinarianProfiles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (p == null) return NotFound();
        if (!User.IsInRole(AppRoles.Admin) && p.UserId != UserId) return NotFound();
        var path = kind switch { "cv" => p.CvPath, "certificate" => p.CertificatePath, "idcard" => p.IdCardPath, _ => null };
        return string.IsNullOrEmpty(path) ? NotFound() : Serve(path, null);
    }

    private IActionResult Serve(string path, string? downloadName)
    {
        var stream = _storage.Open(path);
        if (stream == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, max-age=300";
        var result = File(stream, _storage.GetContentType(path));
        if (downloadName != null) Response.Headers["Content-Disposition"] = $"inline; filename=\"{Uri.EscapeDataString(downloadName)}\"";
        return result;
    }
}
