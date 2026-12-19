using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

[ApiController]
[Authorize(Roles = Roles.Librarian)]
[Route("api/members")]
public class MemberDeletionController : ControllerBase
{
    private readonly MemberDeletionService _service;

    public MemberDeletionController(MemberDeletionService service)
    {
        _service = service;
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] bool confirm = false)
    {
        var result = await _service.DeleteAsync(id, confirm);
        var body = new { code = result.Code, message = result.Message };

        return result.Status switch
        {
            ResultStatus.NotFound => NotFound(body),
            ResultStatus.Conflict => Conflict(body),
            _ => Ok(body)
        };
    }
}