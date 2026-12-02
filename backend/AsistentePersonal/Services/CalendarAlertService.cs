using AsistentePersonal.Data;
using AsistentePersonal.Models;
using Microsoft.EntityFrameworkCore;

namespace AsistentePersonal.Services;

// Sends one email per calendar occurrence whose alert moment has arrived (spec 007, RF-3).
// The caller decides "now"; the service never reads the clock.
public class CalendarAlertService(AppDbContext db, IEmailSender email)
{
    private const int LogLookBackDays = 8;

    public async Task<ReminderOutcome> SendDueAsync(DateTimeOffset utcNow, TimeZoneInfo ownerZone)
    {
        var owner = await db.Users.FindAsync(User.OwnerId);
        if (owner is null)
        {
            return new ReminderOutcome(ReminderResult.Skipped, 0);
        }

        var sent = 0;
        var failed = false;
        foreach (var (reminder, occurrence) in await LoadDueAsync(utcNow, ownerZone))
        {
            var result = await ReserveAndSendAsync(owner, reminder, occurrence, utcNow);
            sent += result == ReminderResult.Sent ? 1 : 0;
            failed |= result == ReminderResult.Failed;
        }

        var outcome = failed ? ReminderResult.Failed : sent > 0 ? ReminderResult.Sent : ReminderResult.Skipped;
        return new ReminderOutcome(outcome, sent);
    }

    // Every due occurrence that has no email yet.
    private async Task<List<(CalendarReminder Reminder, DateOnly Occurrence)>> LoadDueAsync(
        DateTimeOffset utcNow, TimeZoneInfo ownerZone)
    {
        var localNow = TimeZoneInfo.ConvertTime(utcNow, ownerZone).DateTime;
        var since = DateOnly.FromDateTime(localNow).AddDays(-LogLookBackDays);
        var reminders = await db.CalendarReminders.Where(r => r.UserId == User.OwnerId).OrderBy(r => r.Id).ToListAsync();
        var logs = await db.CalendarAlertLogs
            .Where(a => a.OccurrenceDate >= since)
            .Select(a => new { a.ReminderId, a.OccurrenceDate })
            .ToListAsync();
        var sentKeys = logs.Select(a => (a.ReminderId, a.OccurrenceDate)).ToHashSet();

        return reminders
            .SelectMany(r => CalendarRules
                .DueOccurrences(r, localNow, TimeZoneInfo.ConvertTime(r.CreatedAt, ownerZone).DateTime)
                .Select(day => (Reminder: r, Occurrence: day)))
            .Where(item => !sentKeys.Contains((item.Reminder.Id, item.Occurrence)))
            .ToList();
    }

    // Writes the log row first and sends second, in one transaction: the occurrence is only marked if the email went out.
    private async Task<ReminderResult> ReserveAndSendAsync(
        User owner, CalendarReminder reminder, DateOnly occurrence, DateTimeOffset utcNow)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.CalendarAlertLogs.Add(new CalendarAlertLog { ReminderId = reminder.Id, OccurrenceDate = occurrence, SentAt = utcNow });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex) || DatabaseErrors.IsForeignKeyViolation(ex))
        {
            // Another run already sent it, or the reminder was deleted meanwhile.
            db.ChangeTracker.Clear();
            return ReminderResult.Skipped;
        }

        var message = new EmailMessage(
            owner.Email,
            CalendarText.Subject(reminder),
            CalendarText.Body(reminder, occurrence),
            $"calendar-{reminder.Id}-{occurrence:yyyy-MM-dd}");
        if (!await email.SendAsync(message, CancellationToken.None))
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            return ReminderResult.Failed;
        }

        await transaction.CommitAsync();
        return ReminderResult.Sent;
    }
}
