namespace AsistentePersonal.DTOs;

// What the owner sends to create or edit a reminder. Time is "HH:mm"; Repeat is None, Daily, Weekly or Monthly.
public sealed record CalendarReminderRequest(
    string? Title, string? Notes, DateOnly? Date, string? Time, string? Repeat, int? NoticeMinutes);

public sealed record CalendarReminderResponse(
    int Id, string Title, string? Notes, DateOnly Date, string Time, string Repeat, int NoticeMinutes);
