using System.Security.Claims;
using AsistentePersonal.DTOs;
using AsistentePersonal.Models;
using AsistentePersonal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsistentePersonal.Controllers;

// Calendar reminders of the signed-in owner (spec 007, RF-2). The owner comes from the token.
[ApiController]
[Route("api/calendar/reminders")]
[Authorize]
public class CalendarController(CalendarService calendar, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List()
    {
        if (!TryGetOwnerId(out var ownerId))
        {
            return Unauthorized();
        }

        var reminders = await calendar.ListAsync(ownerId);
        return Ok(reminders.Select(ToResponse).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CalendarReminderRequest request)
    {
        if (!TryGetOwnerId(out var ownerId))
        {
            return Unauthorized();
        }

        return ToActionResult(await calendar.CreateAsync(ownerId, ToInput(request), clock.GetUtcNow()));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CalendarReminderRequest request)
    {
        if (!TryGetOwnerId(out var ownerId))
        {
            return Unauthorized();
        }

        return ToActionResult(await calendar.UpdateAsync(ownerId, id, ToInput(request)));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TryGetOwnerId(out var ownerId))
        {
            return Unauthorized();
        }

        var result = await calendar.DeleteAsync(ownerId, id);
        return result.Status == ResultStatus.Ok ? Ok() : NotFound(new { message = result.Message });
    }

    // Ok → 200 with the reminder, Invalid → 400, NotFound → 404. Every error carries the message in Spanish.
    private IActionResult ToActionResult(ServiceResult<CalendarReminder> result) => result.Status switch
    {
        ResultStatus.Ok => Ok(ToResponse(result.Value!)),
        ResultStatus.Invalid => BadRequest(new { message = result.Message }),
        _ => NotFound(new { message = result.Message }),
    };

    private static CalendarInput ToInput(CalendarReminderRequest request) =>
        new(request.Title, request.Notes, request.Date, request.Time, request.Repeat, request.NoticeMinutes);

    private static CalendarReminderResponse ToResponse(CalendarReminder reminder) => new(
        reminder.Id,
        reminder.Title,
        reminder.Notes,
        reminder.Date,
        reminder.Time.ToString("HH:mm"),
        reminder.Repeat.ToString(),
        reminder.NoticeMinutes);

    private bool TryGetOwnerId(out int ownerId) =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out ownerId);
}
