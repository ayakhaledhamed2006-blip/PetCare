using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PetCare.Data;
using PetCare.Helpers;
using PetCare.Interfaces;
using PetCare.Models;
using PetCare.Services;
using PetCare.ViewModels;
using Xunit;

namespace PetCare.Tests;

public class ReminderMathTests
{
    [Fact]
    public void Next_AddsTheRightInterval()
    {
        var d = new DateTime(2026, 1, 31, 9, 0, 0, DateTimeKind.Utc);
        Assert.Equal(d.AddDays(1), ReminderMath.Next(d, Recurrence.Daily));
        Assert.Equal(d.AddDays(7), ReminderMath.Next(d, Recurrence.Weekly));
        Assert.Equal(d.AddMonths(1), ReminderMath.Next(d, Recurrence.Monthly));
        Assert.Equal(d.AddYears(1), ReminderMath.Next(d, Recurrence.Yearly));
        Assert.Equal(d, ReminderMath.Next(d, Recurrence.None));
    }

    [Fact]
    public void AdvanceRecurring_MovesIntoTheFuture_AndResetsNotificationFlags()
    {
        var now = DateTime.UtcNow;
        var r = new CareReminder
        {
            Recurrence = Recurrence.Daily, DueAtUtc = now.AddDays(-5), NotifyBeforeMinutes = 60,
            NotificationSent = true, NotificationSentAtUtc = now
        };
        ReminderMath.AdvanceRecurring(r, now);
        Assert.True(r.DueAtUtc > now);
        Assert.Equal(r.DueAtUtc.AddMinutes(-60), r.NotifyAtUtc);
        Assert.False(r.NotificationSent);
        Assert.Null(r.NotificationSentAtUtc);
    }
}

public class RecommenderTests
{
    [Fact]
    public void SmallHomeLowActivityLittleTime_PrefersCat()
    {
        var result = PetRecommender.Recommend(new QuizAnswers
        { Space = "Small", Activity = "Low", TimeAtHome = "Little", Budget = "Low", Experience = "First" });
        Assert.Equal(PetSpecies.Cat, result[0].Species);
    }

    [Fact]
    public void LargeHomeActiveLotsOfTime_PrefersDog()
    {
        var result = PetRecommender.Recommend(new QuizAnswers
        { Space = "Large", Activity = "High", TimeAtHome = "Lots", Budget = "High", Experience = "Experienced" });
        Assert.Equal(PetSpecies.Dog, result[0].Species);
        Assert.All(result, r => Assert.InRange(r.Score, 5, 98));
    }
}

public class HelperTests
{
    [Fact]
    public void ArticleRenderer_EncodesHtml()
    {
        var html = ArticleRenderer.ToHtml("## Title\n\n<script>alert(1)</script>").ToString()!;
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("<h3>Title</h3>", html);
    }

    [Fact]
    public void ArticleRenderer_RendersBulletLists()
    {
        var html = ArticleRenderer.ToHtml("- one\n- two").ToString()!;
        Assert.Contains("<ul><li>one</li><li>two</li></ul>", html);
    }

    [Fact]
    public void Slugify_ProducesUrlSafeText()
    {
        Assert.Equal("how-much-should-my-dog-eat", UiHelpers.Slugify("How much should my dog eat?"));
    }

    [Fact]
    public void Pretty_SplitsPascalCase()
    {
        Assert.Equal("Reschedule proposed", AppointmentStatus.RescheduleProposed.Pretty());
    }

    [Fact]
    public void AgeHelper_DescribesMonthsAndYears()
    {
        Assert.Equal("3 months", AgeHelper.Describe(DateTime.Today.AddMonths(-3)));
        Assert.Equal("4 years", AgeHelper.Describe(DateTime.Today.AddYears(-4)));
    }
}

/// <summary>Counts notification calls and mimics the unique DedupeKey index.</summary>
internal class FakeNotifier : INotificationService
{
    public List<string?> Keys { get; } = new();
    private readonly HashSet<string> _seen = new();

    public Task<bool> NotifyAsync(string userId, NotificationType type, string title, string message, string? link = null, string? dedupeKey = null)
    {
        Keys.Add(dedupeKey);
        return Task.FromResult(dedupeKey == null || _seen.Add(dedupeKey));
    }
    public Task NotifyManyAsync(IEnumerable<string> userIds, NotificationType type, string title, string message, string? link = null) => Task.CompletedTask;
    public Task NotifyAdminsAsync(NotificationType type, string title, string message, string? link = null) => Task.CompletedTask;
    public Task<PagedResult<Notification>> ListAsync(string userId, bool unreadOnly, int page, int pageSize) => throw new NotImplementedException();
    public Task<List<Notification>> LatestAsync(string userId, int take) => throw new NotImplementedException();
    public Task<int> UnreadCountAsync(string userId) => throw new NotImplementedException();
    public Task<string?> MarkReadAsync(string userId, long id) => throw new NotImplementedException();
    public Task MarkAllReadAsync(string userId) => throw new NotImplementedException();
}

public class ReminderServiceTests
{
    private static ApplicationDbContext NewDb() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<(ApplicationDbContext db, int petId)> SeedPetAsync()
    {
        var db = NewDb();
        var pet = new Pet { OwnerId = "owner1", Name = "Luna", Breed = "Mixed", Species = PetSpecies.Cat, DateOfBirth = DateTime.Today.AddYears(-2) };
        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        return (db, pet.Id);
    }

    private static ReminderFormViewModel Form(int petId, DateTime dueLocal, Recurrence rec = Recurrence.None) => new()
    { PetId = petId, Title = "Booster", Category = ReminderCategory.Vaccination, DueAtLocal = dueLocal, NotifyBeforeMinutes = 60, Recurrence = rec };

    [Fact]
    public async Task Create_RejectsPastDates()
    {
        var (db, petId) = await SeedPetAsync();
        var svc = new ReminderService(db);
        var r = await svc.CreateAsync("owner1", Form(petId, AppTime.NowLocal.AddDays(-1)));
        Assert.False(r.Succeeded);
    }

    [Fact]
    public async Task Create_RejectsSomeoneElsesPet()
    {
        var (db, petId) = await SeedPetAsync();
        var svc = new ReminderService(db);
        var r = await svc.CreateAsync("intruder", Form(petId, AppTime.NowLocal.AddDays(2)));
        Assert.False(r.Succeeded);
    }

    [Fact]
    public async Task Complete_OneOff_MarksCompleted_Recurring_RollsForward()
    {
        var (db, petId) = await SeedPetAsync();
        var svc = new ReminderService(db);
        await svc.CreateAsync("owner1", Form(petId, AppTime.NowLocal.AddDays(2)));
        await svc.CreateAsync("owner1", Form(petId, AppTime.NowLocal.AddDays(3), Recurrence.Weekly));
        var all = await db.CareReminders.OrderBy(x => x.Id).ToListAsync();

        await svc.CompleteAsync("owner1", all[0].Id);
        await svc.CompleteAsync("owner1", all[1].Id);

        var after = await db.CareReminders.OrderBy(x => x.Id).ToListAsync();
        Assert.Equal(ReminderStatus.Completed, after[0].Status);
        Assert.Equal(ReminderStatus.Active, after[1].Status);
        Assert.True(after[1].DueAtUtc > all[1].DueAtUtc.AddDays(1));
    }

    [Fact]
    public async Task Processor_NotifiesOnce_NotTwice()
    {
        var (db, petId) = await SeedPetAsync();
        db.CareReminders.Add(new CareReminder
        {
            PetId = petId, Title = "Rabies", Category = ReminderCategory.Vaccination,
            DueAtUtc = DateTime.UtcNow.AddMinutes(30), NotifyBeforeMinutes = 60, NotifyAtUtc = DateTime.UtcNow.AddMinutes(-30)
        });
        await db.SaveChangesAsync();

        var notifier = new FakeNotifier();
        var processor = new ReminderProcessor(db, notifier, NullLogger<ReminderProcessor>.Instance);

        Assert.Equal(1, await processor.ProcessDueAsync());
        Assert.Equal(0, await processor.ProcessDueAsync());
        Assert.Single(notifier.Keys);
        Assert.True((await db.CareReminders.FirstAsync()).NotificationSent);
    }

    [Fact]
    public async Task Processor_IgnoresCancelledAndFutureReminders()
    {
        var (db, petId) = await SeedPetAsync();
        db.CareReminders.AddRange(
            new CareReminder { PetId = petId, Title = "A", DueAtUtc = DateTime.UtcNow.AddDays(5), NotifyAtUtc = DateTime.UtcNow.AddDays(4) },
            new CareReminder { PetId = petId, Title = "B", DueAtUtc = DateTime.UtcNow, NotifyAtUtc = DateTime.UtcNow.AddHours(-1), Status = ReminderStatus.Cancelled });
        await db.SaveChangesAsync();

        var processor = new ReminderProcessor(db, new FakeNotifier(), NullLogger<ReminderProcessor>.Instance);
        Assert.Equal(0, await processor.ProcessDueAsync());
    }
}
