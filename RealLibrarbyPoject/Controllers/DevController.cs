using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/dev")]
public class DevController : ControllerBase
{
    private readonly OutboxEmailSender _outbox;
    private readonly IConfiguration _config;

    private readonly ILibraryStore _library;

    public DevController(OutboxEmailSender outbox, IConfiguration config, ILibraryStore library)
    {
        _outbox = outbox;
        _config = config;
        _library = library;
    }

    /// <summary>
    /// Test helper: moves a loan's due date to today + daysFromToday (negative = in the past), so the
    /// functional tests can create overdue loans without waiting. Same switch as the email outbox.
    /// </summary>
    [HttpPost("loans/{id:int}/due-date")]
    public async Task<IActionResult> SetDueDate(int id, [FromQuery] int daysFromToday)
    {
        if (!_config.GetValue<bool>("Dev:ExposeOutbox")) return NotFound();

        var loan = (await _library.LoansAsync()).FirstOrDefault(l => l.Id == id);
        if (loan == null) return NotFound();

        loan.DueAt = DateTime.UtcNow.Date.AddHours(12).AddDays(daysFromToday);
        await _library.SaveAsync();
        return Ok(new { loan.Id, loan.DueAt });
    }

    [HttpGet("last-email")]
    public IActionResult LastEmail([FromQuery] string? to = null)
    {
        if (!_config.GetValue<bool>("Dev:ExposeOutbox") || string.IsNullOrWhiteSpace(to))
            return NotFound();

        var message = _outbox.LastTo(to);
        return message == null ? NotFound() : Ok(new { message.To, message.Subject, message.Body });
    }
}