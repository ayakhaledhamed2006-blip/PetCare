using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using PetCare.Data;
using PetCare.Helpers;
using PetCare.Interfaces;
using PetCare.Models;
using PetCare.Services;
using PetCare.ViewModels;
using Xunit;

namespace PetCare.Tests;

/// <summary>Retests of BUG-001 (unrealistic date of birth), BUG-002 (invalid phone number), BUG-003 (monthly reminder day) and BUG-004 (appointment completed too early).</summary>
public class BugFixTests
{
    [Fact]
    public void Bug001_DateOfBirth_MustBeWithinTheLimit()
    {
        var today = DateTime.Today;
        Assert.Null(AgeHelper.BirthDateError(today));
        Assert.Null(AgeHelper.BirthDateError(today.AddYears(-AgeHelper.MaxYears)));
        Assert.NotNull(AgeHelper.BirthDateError(today.AddYears(-AgeHelper.MaxYears).AddDays(-1)));
        Assert.NotNull(AgeHelper.BirthDateError(new DateTime(1800, 1, 1)));
        Assert.NotNull(AgeHelper.BirthDateError(today.AddDays(1)));
        Assert.NotNull(AgeHelper.BirthDateError(null));
    }

    [Theory]
    [InlineData("123", false)]
    [InlineData("012345678", false)]
    [InlineData("01012345678", true)]
    [InlineData("+201012345678", true)]
    [InlineData("1234567890123456", false)]
    [InlineData("01012abc678", false)]
    public void Bug002_PhoneNumber_MustHave10To15Digits(string phone, bool expected)
    {
        foreach (var type in new[] { typeof(ProfileViewModel), typeof(RegisterOwnerViewModel) })
        {
            var vm = Activator.CreateInstance(type)!;
            var context = new ValidationContext(vm) { MemberName = "PhoneNumber" };
            Assert.Equal(expected, Validator.TryValidateProperty(phone, context, new List<ValidationResult>()));
        }
    }

    private static async Task<(ReminderService svc, ApplicationDbContext db, int petId, int id)> CreateReminderAsync(DateTime dueLocal, Recurrence recurrence)
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var pet = new Pet { OwnerId = "owner1", Name = "Luna", Breed = "Mixed", DateOfBirth = DateTime.Today.AddYears(-2) };
        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        var svc = new ReminderService(db);
        var created = await svc.CreateAsync("owner1", Form(0, pet.Id, "Monthly vaccine", dueLocal, recurrence));
        Assert.True(created.Succeeded);
        return (svc, db, pet.Id, (await db.CareReminders.SingleAsync()).Id);
    }

    private static ReminderFormViewModel Form(int id, int petId, string title, DateTime dueLocal, Recurrence recurrence) => new()
    { Id = id, PetId = petId, Title = title, Category = ReminderCategory.Vaccination, DueAtLocal = dueLocal, NotifyBeforeMinutes = 60, Recurrence = recurrence };

    private static async Task<DateTime> DoneAsync(ReminderService svc, ApplicationDbContext db, int id)
    {
        Assert.True((await svc.CompleteAsync("owner1", id)).Succeeded);
        return AppTime.ToLocal((await db.CareReminders.SingleAsync()).DueAtUtc);
    }

    // A year far enough ahead that the dates are always in the future, and not a leap year.
    private static int Year()
    {
        var y = DateTime.Today.Year + 1;
        while (DateTime.IsLeapYear(y + 1)) y++;
        return y;
    }

    [Fact]
    public async Task Bug003_MonthlyReminder_ReturnsToDay31()
    {
        var y = Year();
        var (svc, db, _, id) = await CreateReminderAsync(new DateTime(y, 12, 31, 9, 0, 0), Recurrence.Monthly);
        Assert.Equal(new DateTime(y + 1, 1, 31, 9, 0, 0), await DoneAsync(svc, db, id));
        Assert.Equal(new DateTime(y + 1, 2, 28, 9, 0, 0), await DoneAsync(svc, db, id));
        Assert.Equal(new DateTime(y + 1, 3, 31, 9, 0, 0), await DoneAsync(svc, db, id));
        Assert.Equal(new DateTime(y + 1, 4, 30, 9, 0, 0), await DoneAsync(svc, db, id));
        Assert.Equal(new DateTime(y + 1, 5, 31, 9, 0, 0), await DoneAsync(svc, db, id));
    }

    [Fact]
    public async Task Bug003_EditingTheTitle_KeepsTheOriginalDay()
    {
        var y = Year();
        var (svc, db, petId, id) = await CreateReminderAsync(new DateTime(y, 12, 31, 9, 0, 0), Recurrence.Monthly);
        await DoneAsync(svc, db, id);
        var february = await DoneAsync(svc, db, id);
        Assert.True((await svc.UpdateAsync("owner1", Form(id, petId, "New title", february, Recurrence.Monthly))).Succeeded);
        Assert.Equal(new DateTime(y + 1, 3, 31, 9, 0, 0), await DoneAsync(svc, db, id));
    }

    [Fact]
    public async Task Bug003_EditingTheDate_StartsFromTheNewDay()
    {
        var y = Year();
        var (svc, db, petId, id) = await CreateReminderAsync(new DateTime(y, 12, 31, 9, 0, 0), Recurrence.Monthly);
        await DoneAsync(svc, db, id);
        Assert.True((await svc.UpdateAsync("owner1", Form(id, petId, "Monthly vaccine", new DateTime(y + 1, 2, 10, 9, 0, 0), Recurrence.Monthly))).Succeeded);
        Assert.Equal(new DateTime(y + 1, 3, 10, 9, 0, 0), await DoneAsync(svc, db, id));
    }

    private class FakeAudit : IAuditService
    {
        public Task LogAsync(string? userId, string action, string? entityType = null, string? entityId = null, string? details = null) => Task.CompletedTask;
    }

    // Completes an approved appointment that starts after the given number of minutes (negative = it already started).
    private static async Task<(ServiceResult result, AppointmentStatus status)> CompleteAppointmentAsync(int startsInMinutes)
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new ApplicationUser { Id = "owner1", UserName = "owner1", FullName = "Owner" });
        db.Users.Add(new ApplicationUser { Id = "vet1", UserName = "vet1", FullName = "Vet" });
        db.Pets.Add(new Pet { Id = 1, OwnerId = "owner1", Name = "Luna", Breed = "Mixed", DateOfBirth = DateTime.Today.AddYears(-2) });
        db.VeterinarianProfiles.Add(new VeterinarianProfile { Id = 1, UserId = "vet1", Specialization = "General", ApprovalStatus = ApprovalStatus.Approved });
        db.Appointments.Add(new Appointment
        {
            Id = 1, PetId = 1, OwnerId = "owner1", VeterinarianProfileId = 1, Reason = "Checkup",
            Status = AppointmentStatus.Approved, ScheduledStartUtc = DateTime.UtcNow.AddMinutes(startsInMinutes)
        });
        await db.SaveChangesAsync();
        var service = new AppointmentService(db, new FakeNotifier(), null!, new FakeAudit());
        var result = await service.CompleteAsync("vet1", 1, null);
        return (result, (await db.Appointments.AsNoTracking().SingleAsync()).Status);
    }

    [Theory]
    [InlineData(3 * 24 * 60)]
    [InlineData(5)]
    public async Task Bug004_FutureAppointment_CannotBeCompleted(int startsInMinutes)
    {
        var (result, status) = await CompleteAppointmentAsync(startsInMinutes);
        Assert.False(result.Succeeded);
        Assert.Equal(AppointmentStatus.Approved, status);
    }

    [Fact]
    public async Task Bug004_StartedAppointment_CanBeCompleted()
    {
        var (result, status) = await CompleteAppointmentAsync(-1);
        Assert.True(result.Succeeded);
        Assert.Equal(AppointmentStatus.Completed, status);
    }
}
