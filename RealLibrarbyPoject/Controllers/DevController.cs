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

    public DevController(OutboxEmailSender outbox, IConfiguration config)
    {
        _outbox = outbox;
        _config = config;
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