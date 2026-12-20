using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

[ApiController]
[Authorize(Roles = Roles.Administrator)]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly RoleAdminService _service;

    public AdminController(RoleAdminService service)
    {
        _service = service;
    }

    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles() => Ok(new { roles = await _service.RolesAsync() });

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] string? email = null)
    {
        var users = await _service.ListUsersAsync(email);
        return Ok(new { count = users.Count, users });
    }

    [HttpPut("users/{userId}/role")]
    public async Task<IActionResult> ChangeRole(string userId, [FromBody] ChangeRoleInput input)
    {
        var actingUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _service.ChangeRoleAsync(actingUserId, userId, input.Role);
        var body = new { code = result.Code, message = result.Message, user = result.User };

        return result.Status switch
        {
            ResultStatus.Invalid => BadRequest(body),
            ResultStatus.NotFound => NotFound(body),
            ResultStatus.Conflict => Conflict(body),
            _ => Ok(body)
        };
    }
}