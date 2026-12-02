using System.Globalization;
using AsistentePersonal.Data;
using AsistentePersonal.Models;
using Microsoft.EntityFrameworkCore;

namespace AsistentePersonal.Services;

// The raw values of the form, before validation.
public sealed record CalendarInput(string? Title, string? Notes, DateOnly? Date, string? Time, string? Repeat, int? NoticeMinutes);

// Use cases for calendar reminders (spec 007, RF-2). The caller passes "now"; the service never reads the clock.
public class CalendarService(AppDbContext db)
{
    public const string NotFoundMessage = "Este recordatorio ya no existe.";

    public Task<List<CalendarReminder>> ListAsync(int userId) =>
        db.CalendarReminders
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.Date)
            .ThenBy(r => r.Time)
            .ThenBy(r => r.Id)
            .ToListAsync();

    public async Task<ServiceResult<CalendarReminder>> CreateAsync(int userId, CalendarInput input, DateTimeOffset now)
    {
        var reminder = new CalendarReminder { UserId = userId, CreatedAt = now };
        var error = Apply(reminder, input);
        if (error is not null)
        {
            return ServiceResult<CalendarReminder>.Invalid(error);
        }

        db.CalendarReminders.Add(reminder);
        await db.SaveChangesAsync();
        return ServiceResult<CalendarReminder>.Ok(reminder);
    }

    public async Task<ServiceResult<CalendarReminder>> UpdateAsync(int userId, int id, CalendarInput input)
    {
        var reminder = await db.CalendarReminders.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (reminder is null)
        {
            return ServiceResult<CalendarReminder>.NotFound(NotFoundMessage);
        }

        var error = Apply(reminder, input);
        if (error is not null)
        {
            return ServiceResult<CalendarReminder>.Invalid(error);
        }

        await db.SaveChangesAsync();
        return ServiceResult<CalendarReminder>.Ok(reminder);
    }

    public async Task<ServiceResult> DeleteAsync(int userId, int id)
    {
        var deleted = await db.CalendarReminders.Where(r => r.Id == id && r.UserId == userId).ExecuteDeleteAsync();
        return deleted == 0 ? ServiceResult.NotFound(NotFoundMessage) : ServiceResult.Ok();
    }

    // Validates the form and copies it into the reminder. Returns the first error, or null.
    private static string? Apply(CalendarReminder reminder, CalendarInput input)
    {
        var notice = input.NoticeMinutes ?? 0;
        var error = CalendarRules.Validate(input.Title, input.Notes, notice);
        if (error is not null)
        {
            return error;
        }
        if (input.Date is null
            || !TimeOnly.TryParseExact(input.Time, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            return "Elige la fecha y la hora.";
        }
        if (!Enum.TryParse<RepeatRule>(input.Repeat, ignoreCase: true, out var repeat) || !Enum.IsDefined(repeat))
        {
            return "Elige cada cuánto se repite.";
        }

        reminder.Title = input.Title!.Trim();
        reminder.Notes = TextRules.Normalize(input.Notes);
        reminder.Date = input.Date.Value;
        reminder.Time = time;
        reminder.Repeat = repeat;
        reminder.NoticeMinutes = notice;
        return null;
    }
}
