using AsistentePersonal.Models;

namespace AsistentePersonal.Services;

// The plain-text email of one calendar alert (spec 007, CA-3.4). Day and month names are written here,
// so the text does not depend on the server's culture settings.
public static class CalendarText
{
    private static readonly string[] Weekdays = ["domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"];

    private static readonly string[] Months =
    [
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre",
    ];

    public static string Subject(CalendarReminder reminder) => $"Recordatorio: {reminder.Title}";

    public static string Body(CalendarReminder reminder, DateOnly occurrence)
    {
        var day = $"{Weekdays[(int)occurrence.DayOfWeek]} {occurrence.Day} de {Months[occurrence.Month - 1]}";
        var when = $"{day} a las {reminder.Time.ToString("HH:mm")}";
        var notes = reminder.Notes is null ? "" : $"\n\n{reminder.Notes}";
        return $"{reminder.Title}\n{CalendarRules.NoticeText(reminder.NoticeMinutes)}: {when}.{notes}\n\nAsistente Personal";
    }
}
