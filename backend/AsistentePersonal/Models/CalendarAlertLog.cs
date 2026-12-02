namespace AsistentePersonal.Models;

// One row per occurrence already emailed. (ReminderId, OccurrenceDate) is unique, so each occurrence
// is announced once (spec 007, CA-3.3). Deleting the reminder deletes its rows.
public class CalendarAlertLog
{
    public int Id { get; set; }
    public int ReminderId { get; set; }
    public DateOnly OccurrenceDate { get; set; }
    public DateTimeOffset SentAt { get; set; }
}
