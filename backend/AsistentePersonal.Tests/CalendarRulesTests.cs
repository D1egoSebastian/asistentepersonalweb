using AsistentePersonal.Models;
using AsistentePersonal.Services;

namespace AsistentePersonal.Tests;

// Pure rules of the calendar (spec 007): validation, occurrences and which alerts are due.
public class CalendarRulesTests
{
    // 2026-12-02 is a Wednesday. Times are the owner's wall clock.
    private static readonly DateTime Created = new(2026, 11, 1, 9, 0, 0);

    private static CalendarReminder Reminder(DateOnly date, TimeOnly time, RepeatRule repeat = RepeatRule.None, int notice = 0) =>
        new() { Id = 1, Title = "Pagar internet", Date = date, Time = time, Repeat = repeat, NoticeMinutes = notice };

    // ---- validation (CA-2.2, CA-2.3) ----

    [Theory]
    [InlineData(null, "Escribe un título.")]
    [InlineData("   ", "Escribe un título.")]
    public void Validate_RequiresATitle(string? title, string expected)
    {
        Assert.Equal(expected, CalendarRules.Validate(title, null, 0));
    }

    [Fact]
    public void Validate_RejectsLongTextsAndUnknownNotices()
    {
        Assert.NotNull(CalendarRules.Validate(new string('a', 121), null, 0));
        Assert.NotNull(CalendarRules.Validate("Ok", new string('a', 1001), 0));
        Assert.NotNull(CalendarRules.Validate("Ok", null, 30));
        Assert.Null(CalendarRules.Validate(new string('a', 120), new string('a', 1000), 10080));
    }

    // ---- occurrences ----

    [Fact]
    public void OccursOn_FollowsTheRepeatRule()
    {
        var start = new DateOnly(2026, 12, 2);
        var once = Reminder(start, new TimeOnly(9, 0));
        var daily = Reminder(start, new TimeOnly(9, 0), RepeatRule.Daily);
        var weekly = Reminder(start, new TimeOnly(9, 0), RepeatRule.Weekly);

        Assert.True(CalendarRules.OccursOn(once, start));
        Assert.False(CalendarRules.OccursOn(once, start.AddDays(1)));
        Assert.False(CalendarRules.OccursOn(daily, start.AddDays(-1)));
        Assert.True(CalendarRules.OccursOn(daily, start.AddDays(40)));
        Assert.True(CalendarRules.OccursOn(weekly, start.AddDays(14)));
        Assert.False(CalendarRules.OccursOn(weekly, start.AddDays(10)));
    }

    [Fact]
    public void OccursOn_Monthly_OnThe31st_FallsOnTheLastDayOfShortMonths()
    {
        var monthly = Reminder(new DateOnly(2026, 12, 31), new TimeOnly(9, 0), RepeatRule.Monthly);

        Assert.True(CalendarRules.OccursOn(monthly, new DateOnly(2027, 2, 28)));
        Assert.True(CalendarRules.OccursOn(monthly, new DateOnly(2027, 3, 31)));
        Assert.False(CalendarRules.OccursOn(monthly, new DateOnly(2027, 3, 30)));
        Assert.False(CalendarRules.OccursOn(monthly, new DateOnly(2026, 11, 30)));
    }

    // ---- due alerts (CA-3.1, CA-3.2) ----

    [Fact]
    public void Due_WhenTheAlertMomentIsWithinTheLastDay()
    {
        var reminder = Reminder(new DateOnly(2026, 12, 2), new TimeOnly(9, 0));

        Assert.Empty(CalendarRules.DueOccurrences(reminder, new DateTime(2026, 12, 2, 8, 59, 0), Created));
        Assert.Equal([new DateOnly(2026, 12, 2)], CalendarRules.DueOccurrences(reminder, new DateTime(2026, 12, 2, 9, 17, 0), Created));
        Assert.Empty(CalendarRules.DueOccurrences(reminder, new DateTime(2026, 12, 3, 9, 30, 0), Created));
    }

    [Fact]
    public void Due_SubtractsTheNotice()
    {
        // One day before a 10:00 occurrence on the 3rd: the alert moment is the 2nd at 10:00.
        var reminder = Reminder(new DateOnly(2026, 12, 3), new TimeOnly(10, 0), notice: 1440);

        Assert.Empty(CalendarRules.DueOccurrences(reminder, new DateTime(2026, 12, 2, 9, 17, 0), Created));
        Assert.Equal([new DateOnly(2026, 12, 3)], CalendarRules.DueOccurrences(reminder, new DateTime(2026, 12, 2, 10, 17, 0), Created));
    }

    [Fact]
    public void Due_ForARepeatingReminder_ReturnsTodaysOccurrence()
    {
        var weekly = Reminder(new DateOnly(2026, 11, 4), new TimeOnly(7, 30), RepeatRule.Weekly, notice: 60);

        // 2026-12-02 is four weeks later; the alert moment is 6:30.
        Assert.Equal([new DateOnly(2026, 12, 2)], CalendarRules.DueOccurrences(weekly, new DateTime(2026, 12, 2, 7, 17, 0), Created));
    }

    [Fact]
    public void Due_SkipsAlertMomentsBeforeTheReminderWasCreated()
    {
        var reminder = Reminder(new DateOnly(2026, 12, 2), new TimeOnly(9, 0));
        var createdAfter = new DateTime(2026, 12, 2, 10, 0, 0);

        Assert.Empty(CalendarRules.DueOccurrences(reminder, new DateTime(2026, 12, 2, 10, 17, 0), createdAfter));
    }

    [Theory]
    [InlineData(0, "Es ahora")]
    [InlineData(60, "Falta 1 hora")]
    [InlineData(1440, "Falta 1 día")]
    [InlineData(10080, "Falta 1 semana")]
    public void NoticeText_SaysHowMuchIsLeft(int minutes, string expected)
    {
        Assert.Equal(expected, CalendarRules.NoticeText(minutes));
    }
}
