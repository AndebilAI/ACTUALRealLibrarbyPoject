using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth")]
public class PasswordResetController : ControllerBase
{
    private readonly PasswordResetService _service;

    public PasswordResetController(PasswordResetService service)
    {
        _service = service;
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordInput input)
    {
        var linkBase = $"{Request.Scheme}://{Request.Host}";
        return ToResponse(await _service.RequestResetAsync(input, linkBase));
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordInput input) =>
        ToResponse(await _service.ResetAsync(input));

    private IActionResult ToResponse(AccountResult result)
    {
        var body = new { code = result.Code, message = result.Message, errors = result.Errors };
        return result.Status == ResultStatus.Invalid ? BadRequest(body) : Ok(body);
    }
}