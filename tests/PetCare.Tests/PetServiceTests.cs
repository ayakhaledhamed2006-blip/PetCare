using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PetCare.Data;
using PetCare.Interfaces;
using PetCare.Models;
using PetCare.Services;
using PetCare.ViewModels;
using Xunit;

namespace PetCare.Tests;

/// <summary>Tests for the pet owner's "My pets" feature (PetService). Goal: 100% line and branch coverage.</summary>
public class PetServiceTests
{
    // ---------- test helpers ----------

    private class FakeStorage : IFileStorage
    {
        public bool SaveWorks { get; set; } = true;
        public List<string?> Deleted { get; } = new();
        public Task<ServiceResult<StoredFile>> SaveAsync(IFormFile file, string category, UploadKind kind) =>
            Task.FromResult(SaveWorks
                ? ServiceResult<StoredFile>.Ok(new StoredFile("pets/new.png", file.FileName, "image/png", file.Length))
                : ServiceResult<StoredFile>.Fail("The file is not a valid image."));
        public Stream? Open(string relativePath) => null;
        public string GetContentType(string relativePath) => "image/png";
        public void Delete(string? relativePath) => Deleted.Add(relativePath);
    }

    private class FakeAudit : IAuditService
    {
        public List<string> Actions { get; } = new();
        public Task LogAsync(string? userId, string action, string? entityType = null, string? entityId = null, string? details = null)
        { Actions.Add(action); return Task.CompletedTask; }
    }

    private readonly ApplicationDbContext _db =
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly FakeStorage _storage = new();
    private readonly FakeNotifier _notify = new();
    private readonly FakeAudit _audit = new();
    private PetService Service => new(_db, _storage, _notify, _audit);

    private static IFormFile Photo(int bytes) => new FormFile(new MemoryStream(new byte[bytes]), 0, bytes, "Photo", "luna.png");

    private static PetFormViewModel Form(int id = 0, DateTime? dob = null, IFormFile? photo = null, string? health = null, bool removePhoto = false) => new()
    {
        Id = id, Name = "  Luna ", Species = PetSpecies.Cat, Gender = PetGender.Female, Breed = " Persian ",
        DateOfBirth = dob ?? DateTime.Today.AddYears(-2), Photo = photo, HealthStatus = health, RemovePhoto = removePhoto
    };

    private async Task<Pet> AddPetAsync(string name, string owner = "owner1", PetSpecies species = PetSpecies.Dog,
        int ageYears = 2, string breed = "Baladi", bool deleted = false, string? photo = null)
    {
        var pet = new Pet { OwnerId = owner, Name = name, Breed = breed, Species = species, DateOfBirth = DateTime.Today.AddYears(-ageYears),
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(_db.Pets.Count()), IsDeleted = deleted, PhotoPath = photo };
        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();
        return pet;
    }

    private static List<string> Names(List<Pet> pets) => pets.Select(p => p.Name).ToList();

    // ---------- ListAsync: the "My pets" page ----------

    [Fact] // TC-PS-01
    public async Task List_ShowsOnlyMyPets_SortedByName()
    {
        await AddPetAsync("Max"); await AddPetAsync("Bella");
        await AddPetAsync("Other", owner: "owner2"); await AddPetAsync("Gone", deleted: true);
        Assert.Equal(new[] { "Bella", "Max" }, Names(await Service.ListAsync("owner1", null, null, null)));
    }

    [Fact] // TC-PS-02
    public async Task List_SearchesByNameOrBreed()
    {
        await AddPetAsync("Luna", breed: "Persian"); await AddPetAsync("Max", breed: "Husky");
        Assert.Equal(new[] { "Luna" }, Names(await Service.ListAsync("owner1", "  Lun ", null, null)));
        Assert.Equal(new[] { "Max" }, Names(await Service.ListAsync("owner1", "Husky", null, null)));
        Assert.Equal(2, (await Service.ListAsync("owner1", "   ", null, null)).Count);
    }

    [Fact] // TC-PS-03
    public async Task List_FiltersBySpecies()
    {
        await AddPetAsync("Luna", species: PetSpecies.Cat); await AddPetAsync("Max", species: PetSpecies.Dog);
        Assert.Equal(new[] { "Luna" }, Names(await Service.ListAsync("owner1", null, PetSpecies.Cat, null)));
    }

    [Theory] // TC-PS-04 .. TC-PS-07
    [InlineData("youngest", new[] { "Puppy", "Adult", "Senior" })]
    [InlineData("oldest", new[] { "Senior", "Adult", "Puppy" })]
    [InlineData("newest", new[] { "Puppy", "Senior", "Adult" })]
    [InlineData("anything-else", new[] { "Adult", "Puppy", "Senior" })]
    public async Task List_SortsAsAsked(string sort, string[] expected)
    {
        await AddPetAsync("Adult", ageYears: 5); await AddPetAsync("Senior", ageYears: 12); await AddPetAsync("Puppy", ageYears: 1);
        Assert.Equal(expected, Names(await Service.ListAsync("owner1", null, null, sort)));
    }

    // ---------- CreateAsync: "Add a pet" ----------

    [Fact] // TC-PS-08
    public async Task Create_WithoutPhoto_SavesTrimmedPet()
    {
        var result = await Service.CreateAsync("owner1", Form(health: "  Healthy "));
        Assert.True(result.Succeeded);
        var pet = await _db.Pets.SingleAsync();
        Assert.Equal(("Luna", "Persian", "Healthy", "owner1"), (pet.Name, pet.Breed, pet.HealthStatus, pet.OwnerId));
        Assert.Null(pet.PhotoPath);
        Assert.Contains("Pet added", _audit.Actions);
    }

    [Fact] // TC-PS-09
    public async Task Create_WithPhoto_SavesThePhotoPath()
    {
        var result = await Service.CreateAsync("owner1", Form(photo: Photo(10)));
        Assert.True(result.Succeeded);
        Assert.Equal("pets/new.png", result.Value!.PhotoPath);
        Assert.Null(result.Value.HealthStatus);
    }

    [Fact] // TC-PS-10
    public async Task Create_WithEmptyPhotoFile_IgnoresThePhoto()
    {
        var result = await Service.CreateAsync("owner1", Form(photo: Photo(0)));
        Assert.True(result.Succeeded);
        Assert.Null(result.Value!.PhotoPath);
    }

    [Fact] // TC-PS-11
    public async Task Create_WhenThePhotoIsRejected_SavesNothing()
    {
        _storage.SaveWorks = false;
        var result = await Service.CreateAsync("owner1", Form(photo: Photo(10)));
        Assert.Equal("The file is not a valid image.", result.Error);
        Assert.Empty(_db.Pets);
    }

    [Fact] // TC-PS-12
    public async Task Create_WithBadDateOfBirth_SavesNothing()
    {
        var result = await Service.CreateAsync("owner1", Form(dob: DateTime.Today.AddDays(1)));
        Assert.Equal("The date of birth cannot be in the future.", result.Error);
        Assert.Empty(_db.Pets);
    }

    // ---------- UpdateAsync: "Edit pet" ----------

    [Fact] // TC-PS-13
    public async Task Update_SomeoneElsesPet_IsRefused()
    {
        var pet = await AddPetAsync("Max", owner: "owner2");
        var result = await Service.UpdateAsync("owner1", Form(id: pet.Id));
        Assert.Equal("Pet not found.", result.Error);
    }

    [Fact] // TC-PS-14
    public async Task Update_WithBadDateOfBirth_ChangesNothing()
    {
        var pet = await AddPetAsync("Max");
        var result = await Service.UpdateAsync("owner1", Form(id: pet.Id, dob: new DateTime(1800, 1, 1)));
        Assert.Equal("The date of birth cannot be more than 40 years ago.", result.Error);
        Assert.Equal("Max", (await _db.Pets.SingleAsync()).Name);
    }

    [Fact] // TC-PS-15
    public async Task Update_WithoutPhoto_KeepsTheOldPhoto()
    {
        var pet = await AddPetAsync("Max", photo: "pets/old.png");
        var result = await Service.UpdateAsync("owner1", Form(id: pet.Id, health: " Allergic "));
        Assert.True(result.Succeeded);
        Assert.Equal(("Luna", "Allergic", "pets/old.png"), (pet.Name, pet.HealthStatus, pet.PhotoPath));
        Assert.Empty(_storage.Deleted);
    }

    [Fact] // TC-PS-16
    public async Task Update_WithNewPhoto_ReplacesAndDeletesTheOldOne()
    {
        var pet = await AddPetAsync("Max", photo: "pets/old.png");
        var result = await Service.UpdateAsync("owner1", Form(id: pet.Id, photo: Photo(10)));
        Assert.True(result.Succeeded);
        Assert.Equal("pets/new.png", pet.PhotoPath);
        Assert.Equal(new[] { "pets/old.png" }, _storage.Deleted);
    }

    [Fact] // TC-PS-17
    public async Task Update_RemovePhoto_DeletesThePhoto()
    {
        var pet = await AddPetAsync("Max", photo: "pets/old.png");
        var result = await Service.UpdateAsync("owner1", Form(id: pet.Id, photo: Photo(0), removePhoto: true));
        Assert.True(result.Succeeded);
        Assert.Null(pet.PhotoPath);
        Assert.Equal(new[] { "pets/old.png" }, _storage.Deleted);
    }

    [Fact] // TC-PS-18
    public async Task Update_WhenThePhotoIsRejected_ChangesNothing()
    {
        var pet = await AddPetAsync("Max", photo: "pets/old.png");
        _storage.SaveWorks = false;
        var result = await Service.UpdateAsync("owner1", Form(id: pet.Id, photo: Photo(10)));
        Assert.Equal("The file is not a valid image.", result.Error);
        Assert.Equal(("Max", "pets/old.png"), (pet.Name, pet.PhotoPath));
    }

    // ---------- DeleteAsync: "Remove pet" ----------

    [Fact] // TC-PS-19
    public async Task Delete_SomeoneElsesPet_IsRefused()
    {
        var pet = await AddPetAsync("Max", owner: "owner2");
        Assert.Equal("Pet not found.", (await Service.DeleteAsync("owner1", pet.Id)).Error);
        Assert.False(pet.IsDeleted);
    }

    [Fact] // TC-PS-20
    public async Task Delete_HidesThePet_CancelsWhatIsOpen_AndKeepsHistory()
    {
        var pet = await AddPetAsync("Max", photo: "pets/max.png");
        var vet = new VeterinarianProfile { UserId = "vet1", Specialization = "Small animals" };
        _db.VeterinarianProfiles.Add(vet);
        _db.CareReminders.AddRange(
            new CareReminder { PetId = pet.Id, Title = "Booster", Status = ReminderStatus.Active, DueAtUtc = DateTime.UtcNow.AddDays(3) },
            new CareReminder { PetId = pet.Id, Title = "Old", Status = ReminderStatus.Completed, DueAtUtc = DateTime.UtcNow.AddDays(-3) });
        _db.Appointments.AddRange(
            new Appointment { PetId = pet.Id, OwnerId = "owner1", VeterinarianProfile = vet, Reason = "Checkup", Status = AppointmentStatus.Approved, ScheduledStartUtc = DateTime.UtcNow.AddDays(2) },
            new Appointment { PetId = pet.Id, OwnerId = "owner1", VeterinarianProfile = vet, Reason = "Past visit", Status = AppointmentStatus.Completed, ScheduledStartUtc = DateTime.UtcNow.AddDays(-9) });
        _db.MedicalRecords.Add(new MedicalRecord { PetId = pet.Id, Title = "Rabies", CreatedByUserId = "vet1",
            Attachments = { new MedicalAttachment { StoredPath = "records/x-ray.pdf", OriginalName = "x-ray.pdf" } } });
        await _db.SaveChangesAsync();

        Assert.True((await Service.DeleteAsync("owner1", pet.Id)).Succeeded);

        Assert.True(pet.IsDeleted);
        Assert.Null(pet.PhotoPath);
        Assert.Equal(new[] { ReminderStatus.Cancelled, ReminderStatus.Completed }, _db.CareReminders.OrderBy(r => r.Id).Select(r => r.Status));
        Assert.Equal(new[] { AppointmentStatus.Cancelled, AppointmentStatus.Completed }, _db.Appointments.OrderBy(a => a.Id).Select(a => a.Status));
        Assert.Single(_notify.Keys);
        Assert.Empty(_db.MedicalRecords);
        Assert.Equal(new[] { "records/x-ray.pdf", "pets/max.png" }, _storage.Deleted);
        Assert.Contains("Pet deleted", _audit.Actions);
    }

    // ---------- ListPatientsAsync: the vet's list of patients ----------

    [Fact] // TC-PS-21
    public async Task Patients_OnlyPetsTheVetHasApprovedOrSeen_AndSearchWorks()
    {
        _db.Users.AddRange(new ApplicationUser { Id = "owner1", FullName = "Mona Ali" }, new ApplicationUser { Id = "owner2", FullName = "Omar Said" });
        var vet = new VeterinarianProfile { UserId = "vet1", Specialization = "Small animals" };
        _db.VeterinarianProfiles.Add(vet);
        var seen = await AddPetAsync("Luna"); var approved = await AddPetAsync("Max", owner: "owner2");
        var onlyRequested = await AddPetAsync("Kiki"); var removed = await AddPetAsync("Gone", deleted: true);
        foreach (var (pet, status) in new[] { (seen, AppointmentStatus.Completed), (approved, AppointmentStatus.Approved),
                                               (onlyRequested, AppointmentStatus.Requested), (removed, AppointmentStatus.Completed) })
            _db.Appointments.Add(new Appointment { PetId = pet.Id, OwnerId = pet.OwnerId, VeterinarianProfile = vet, Reason = "Visit", Status = status });
        await _db.SaveChangesAsync();

        Assert.Equal(new[] { "Luna", "Max" }, Names(await Service.ListPatientsAsync("vet1", null)));
        Assert.Equal(new[] { "Max" }, Names(await Service.ListPatientsAsync("vet1", " Omar ")));
        Assert.Empty(await Service.ListPatientsAsync("vet2", null));
    }
}
