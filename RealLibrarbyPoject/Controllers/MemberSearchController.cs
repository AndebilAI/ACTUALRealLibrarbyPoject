using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

[ApiController]
[Authorize(Roles = Roles.Librarian)]
[Route("api/members")]
public class MemberSearchController : ControllerBase
{
    private readonly MemberSearchService _service;

    public MemberSearchController(MemberSearchService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string? search = null)
    {
        var result = await _service.SearchAsync(search);

        if (result.Status == ResultStatus.Invalid)
            return BadRequest(new { code = result.Code, message = result.Message });

        return Ok(new
        {
            code = result.Code,
            message = result.Message,
            count = result.Members.Count,
            members = result.Members
        });
    }
}