using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

/// <summary>Loan register, overdue list and loan extension. Librarians only.</summary>
[ApiController]
[Authorize(Roles = Roles.Librarian)]
[Route("api/loans")]
public class LoansController : ControllerBase
{
    private readonly BookService _books;

    public LoansController(BookService books) => _books = books;

    /// <summary>Books that are borrowed now: book, member, loan date, due date.</summary>
    [HttpGet]
    public async Task<IActionResult> Current() => Ok(await _books.CurrentLoansAsync());

    /// <summary>Overdue loans with the number of days late, longest first.</summary>
    [HttpGet("overdue")]
    public async Task<IActionResult> Overdue() => Ok(await _books.OverdueLoansAsync());

    [HttpPost("{id:int}/extend")]
    public async Task<IActionResult> Extend(int id)
    {
        var result = await _books.ExtendLoanAsync(id);
        var body = new { code = result.Code, message = result.Message, loan = result.Loan };
        return result.Status switch
        {
            ResultStatus.NotFound => NotFound(body),
            ResultStatus.Conflict => Conflict(body),
            _ => Ok(body)
        };
    }
}
