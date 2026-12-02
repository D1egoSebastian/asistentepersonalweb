using AsistentePersonal.Models;
using AsistentePersonal.Services;
using Microsoft.EntityFrameworkCore;

namespace AsistentePersonal.Tests;

// Calendar reminders against the test database (spec 007): the form, and the alert emails.
public class CalendarServiceTests
{
    private static readonly TimeZoneInfo OwnerZone = TimeZoneInfo.FindSystemTimeZoneById("America/La_Paz");

    // 2026-12-02 13:17 UTC is 9:17 in La Paz (UTC-4).
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 13, 17, 0, TimeSpan.Zero);

    private static CalendarInput Input(string title = "Pagar internet", string time = "09:00", string repeat = "None", int notice = 0) =>
        new(title, null, new DateOnly(2026, 12, 2), time, repeat, notice);

    private static async Task SeedOwnerAsync(Data.AppDbContext db)
    {
        db.Users.Add(new User { Id = User.OwnerId, Email = "dueno@ejemplo.com", PasswordHash = "hash", CreatedAt = Now.AddDays(-90) });
        await db.SaveChangesAsync();
    }

    // ---- RF-2: the form ----

    [Fact]
    public async Task Create_SavesTheReminder_AndListReturnsItInOrder()
    {
        await using var db = await TestDatabase.CreateEmptyContextAsync();
        await SeedOwnerAsync(db);
        var service = new CalendarService(db);

        await service.CreateAsync(User.OwnerId, Input("Tarde", "18:30"), Now);
        var created = await service.CreateAsync(User.OwnerId, Input("Mañana", "07:00", "Weekly", 60), Now);

        Assert.Equal(ResultStatus.Ok, created.Status);
        var list = await service.ListAsync(User.OwnerId);
        Assert.Equal(["Mañana", "Tarde"], list.Select(r => r.Title));
        Assert.Equal(RepeatRule.Weekly, list[0].Repeat);
        Assert.Equal(new TimeOnly(7, 0), list[0].Time);
    }

    [Fact]
    public async Task Create_RejectsAMissingTimeOrRepeat()
    {
        await using var db = await TestDatabase.CreateEmptyContextAsync();
        await SeedOwnerAsync(db);
        var service = new CalendarService(db);

        var noTime = await service.CreateAsync(User.OwnerId, Input(time: "9am"), Now);
        var badRepeat = await service.CreateAsync(User.OwnerId, Input(repeat: "Yearly"), Now);

        Assert.Equal("Elige la fecha y la hora.", noTime.Message);
        Assert.Equal("Elige cada cuánto se repite.", badRepeat.Message);
        Assert.Equal(0, await db.CalendarReminders.CountAsync());
    }

    [Fact]
    public async Task UpdateAndDelete_OnlyTouchTheOwnersReminder()
    {
        await using var db = await TestDatabase.CreateEmptyContextAsync();
        await SeedOwnerAsync(db);
        var service = new CalendarService(db);
        var reminder = (await service.CreateAsync(User.OwnerId, Input(), Now)).Value!;

        var updated = await service.UpdateAsync(User.OwnerId, reminder.Id, Input("Pagar luz", "10:15", "Monthly", 1440));
        var otherOwner = await service.DeleteAsync(User.OwnerId + 1, reminder.Id);

        Assert.Equal("Pagar luz", updated.Value!.Title);
        Assert.Equal(ResultStatus.NotFound, otherOwner.Status);
        Assert.Equal(ResultStatus.Ok, (await service.DeleteAsync(User.OwnerId, reminder.Id)).Status);
        Assert.Equal(ResultStatus.NotFound, (await service.UpdateAsync(User.OwnerId, reminder.Id, Input())).Status);
    }

    // ---- RF-3: the alert emails ----

    [Fact]
    public async Task Alerts_SendOneEmailPerDueOccurrence_OnlyOnce()
    {
        await using var db = await TestDatabase.CreateEmptyContextAsync();
        await SeedOwnerAsync(db);
        await new CalendarService(db).CreateAsync(User.OwnerId, Input() with { Notes = "Antes del día 5" }, Now.AddDays(-3));
        var sender = new FakeEmailSender();
        var alerts = new CalendarAlertService(db, sender);

        var first = await alerts.SendDueAsync(Now, OwnerZone);
        var second = await alerts.SendDueAsync(Now.AddHours(1), OwnerZone);

        Assert.Equal(new ReminderOutcome(ReminderResult.Sent, 1), first);
        Assert.Equal(ReminderResult.Skipped, second.Result);
        var message = Assert.Single(sender.Messages);
        Assert.Equal("Recordatorio: Pagar internet", message.Subject);
        Assert.Equal("Pagar internet\nEs ahora: miércoles 2 de diciembre a las 09:00.\n\nAntes del día 5\n\nAsistente Personal", message.Text);
        Assert.Equal("dueno@ejemplo.com", message.To);
        Assert.StartsWith("calendar-", message.IdempotencyKey);
    }

    [Fact]
    public async Task Alerts_WhenTheEmailFails_AreRetriedOnTheNextRun()
    {
        await using var db = await TestDatabase.CreateEmptyContextAsync();
        await SeedOwnerAsync(db);
        await new CalendarService(db).CreateAsync(User.OwnerId, Input(), Now.AddDays(-3));
        var sender = new FakeEmailSender { Accepts = false };
        var alerts = new CalendarAlertService(db, sender);

        var failed = await alerts.SendDueAsync(Now, OwnerZone);
        sender.Accepts = true;
        var retried = await alerts.SendDueAsync(Now.AddHours(1), OwnerZone);

        Assert.Equal(ReminderResult.Failed, failed.Result);
        Assert.Equal(new ReminderOutcome(ReminderResult.Sent, 1), retried);
        Assert.Equal(1, await db.CalendarAlertLogs.CountAsync());
    }

    [Fact]
    public async Task Alerts_BeforeTheAlertMoment_SendNothing()
    {
        await using var db = await TestDatabase.CreateEmptyContextAsync();
        await SeedOwnerAsync(db);
        await new CalendarService(db).CreateAsync(User.OwnerId, Input(time: "11:00"), Now.AddDays(-3));
        var sender = new FakeEmailSender();

        var outcome = await new CalendarAlertService(db, sender).SendDueAsync(Now, OwnerZone);

        Assert.Equal(ReminderResult.Skipped, outcome.Result);
        Assert.Empty(sender.Messages);
    }
}
