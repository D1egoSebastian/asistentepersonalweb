namespace AsistentePersonal.Models;

public enum RepeatRule
{
    None,
    Daily,
    Weekly,
    Monthly
}

// A calendar reminder (spec 007). Date and Time are the owner's wall clock (OWNER_TIME_ZONE).
// NoticeMinutes is how long before each occurrence the email goes out: 0, 60, 1440 or 10080.
public class CalendarReminder
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = null!;
    public string? Notes { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly Time { get; set; }
    public RepeatRule Repeat { get; set; }
    public int NoticeMinutes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
