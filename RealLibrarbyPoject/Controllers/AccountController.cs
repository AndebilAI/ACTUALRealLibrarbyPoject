using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

[ApiController]
[Authorize]
[Route("api/account")]
public class AccountController : ControllerBase
{
    private readonly MyAccountService _service;

    public AccountController(MyAccountService service)
    {
        _service = service;
    }

    // No id in the URL on purpose: it always shows the account of whoever is logged in.
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _service.GetAsync(userId, DateTime.UtcNow);

        if (result.Status == ResultStatus.NotFound)
            return NotFound(new { code = result.Code, message = result.Message });

        var account = result.Account!;
        return Ok(new
        {
            code = result.Code,
            message = result.Message,
            member = account.Member,
            activeLoans = account.ActiveLoans,
            activeReservations = account.ActiveReservations,
            loanHistory = account.LoanHistory
        });
    }
}