using AsistentePersonal.Models;

namespace AsistentePersonal.Services;

// Pure rules of the calendar (spec 007). Times are the owner's wall clock; no database, no clock.
public static class CalendarRules
{
    public const int MaxTitleLength = 120;
    public const int MaxNotesLength = 1000;

    // A day of look-back: alerts missed while the scheduled flow did not run are still sent (spec 007, section 9).
    private static readonly TimeSpan Window = TimeSpan.FromHours(24);

    private static readonly int[] Notices = [0, 60, 1440, 10080];

    // The message for the first broken rule, or null when the reminder is valid (CA-2.2, CA-2.3).
    public static string? Validate(string? title, string? notes, int noticeMinutes)
    {
        if (TextRules.IsBlank(title))
        {
            return "Escribe un título.";
        }
        if (TextRules.CountChars(title!.Trim()) > MaxTitleLength)
        {
            return $"El título puede tener hasta {MaxTitleLength} caracteres.";
        }
        if (notes is not null && TextRules.CountChars(notes.Trim()) > MaxNotesLength)
        {
            return "Las notas pueden tener hasta 1.000 caracteres.";
        }
        return Notices.Contains(noticeMinutes) ? null : "Elige cuándo avisarte.";
    }

    // True when the reminder has an occurrence on that day. A monthly reminder on the 31st falls on
    // the last day of shorter months.
    public static bool OccursOn(CalendarReminder reminder, DateOnly day)
    {
        if (day < reminder.Date)
        {
            return false;
        }
        return reminder.Repeat switch
        {
            RepeatRule.Daily => true,
            RepeatRule.Weekly => (day.DayNumber - reminder.Date.DayNumber) % 7 == 0,
            RepeatRule.Monthly => day.Day == Math.Min(reminder.Date.Day, DateTime.DaysInMonth(day.Year, day.Month)),
            _ => day == reminder.Date,
        };
    }

    // Occurrence dates whose alert moment (occurrence minus notice) is in the last day, up to now,
    // and not before the reminder was created (CA-3.1, CA-3.2).
    public static IReadOnlyList<DateOnly> DueOccurrences(CalendarReminder reminder, DateTime localNow, DateTime localCreatedAt)
    {
        var notice = TimeSpan.FromMinutes(reminder.NoticeMinutes);
        var windowStart = localNow - Window;
        var due = new List<DateOnly>();
        for (var day = DateOnly.FromDateTime(windowStart + notice); day <= DateOnly.FromDateTime(localNow + notice); day = day.AddDays(1))
        {
            var alertAt = day.ToDateTime(reminder.Time) - notice;
            if (OccursOn(reminder, day) && alertAt > windowStart && alertAt <= localNow && alertAt >= localCreatedAt)
            {
                due.Add(day);
            }
        }
        return due;
    }

    // How much is left until the occurrence, for the email.
    public static string NoticeText(int noticeMinutes) => noticeMinutes switch
    {
        60 => "Falta 1 hora",
        1440 => "Falta 1 día",
        10080 => "Falta 1 semana",
        _ => "Es ahora",
    };
}
