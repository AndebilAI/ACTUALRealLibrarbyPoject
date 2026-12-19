using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

[ApiController]
[Authorize(Roles = Roles.Librarian)]
[Route("api/members")]
public class MembersController : ControllerBase
{
    private readonly MemberService _members;

    public MembersController(MemberService members) => _members = members;

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) =>
        await _members.GetAsync(id) is { } member ? Ok(member) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Add(AddMemberInput input)
    {
        var result = await _members.AddAsync(input);
        var body = new { code = result.Code, message = result.Message, member = result.Member, errors = result.Errors };

        return result.Status switch
        {
            ResultStatus.Created => CreatedAtAction(nameof(Get), new { id = result.Member!.Id }, body),
            ResultStatus.Invalid => BadRequest(body),
            ResultStatus.NotFound => NotFound(body),
            ResultStatus.Conflict => Conflict(body),
            _ => Ok(body)
        };
    }
}