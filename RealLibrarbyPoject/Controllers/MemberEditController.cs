using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

[ApiController]
[Authorize(Roles = Roles.Librarian)]
[Route("api/members")]
public class MemberEditController : ControllerBase
{
    private readonly MemberEditService _service;

    public MemberEditController(MemberEditService service)
    {
        _service = service;
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateMemberInput input)
    {
        var result = await _service.UpdateAsync(id, input);
        var body = new { code = result.Code, message = result.Message, member = result.Member, errors = result.Errors };

        return result.Status switch
        {
            ResultStatus.NotFound => NotFound(body),
            ResultStatus.Invalid => BadRequest(body),
            ResultStatus.Conflict => Conflict(body),
            _ => Ok(body)
        };
    }
}