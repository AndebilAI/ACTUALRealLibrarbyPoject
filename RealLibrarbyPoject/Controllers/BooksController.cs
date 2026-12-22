using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Data;
using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Controllers;

[ApiController]
[Authorize]
[Route("api/books")]
public class BooksController : ControllerBase
{
    private readonly BookService _books;

    public BooksController(BookService books) => _books = books;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] BookQuery query) => ToActionResult(await _books.PageAsync(query));

    [HttpGet("available")]
    public async Task<IActionResult> Available([FromQuery] BookQuery query) =>
        ToActionResult(await _books.PageAsync(query, onlyAvailable: true));

    [Authorize(Roles = Roles.Librarian)]
    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory([FromQuery] BookQuery query) =>
        ToActionResult(await _books.PageAsync(query));

    [HttpGet("isbn")]
    public async Task<IActionResult> ByIsbn([FromQuery] string? isbn) =>
        ToActionResult(await _books.FindByIsbnAsync(isbn));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) =>
        await _books.GetAsync(id) is { } book ? Ok(book) : NotFound();

    [Authorize(Roles = Roles.Librarian)]
    [HttpPost]
    public async Task<IActionResult> Add(AddBookInput input) => ToActionResult(await _books.AddAsync(input));

    [Authorize(Roles = Roles.Librarian)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, BookInput input) =>
        ToActionResult(await _books.UpdateAsync(id, input));

    [Authorize(Roles = Roles.Librarian)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] bool confirm = false)
    {
        var result = await _books.DeleteAsync(id, confirm);
        return result.Status == ResultStatus.Ok ? NoContent() : ToActionResult(result);
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpGet("{id:int}/loans")]
    public async Task<IActionResult> Loans(int id) =>
        await _books.HistoryAsync(id) is { } loans ? Ok(loans) : NotFound();

    [HttpPost("{id:int}/borrow")]
    public async Task<IActionResult> Borrow(int id) => ToActionResult(await _books.BorrowAsync(id, UserId));

    [HttpPost("{id:int}/return")]
    public async Task<IActionResult> Return(int id) => ToActionResult(await _books.ReturnAsync(id, UserId));

    [HttpPost("{id:int}/reservations")]
    public async Task<IActionResult> Reserve(int id) => ToActionResult(await _books.ReserveAsync(id, UserId));

    [HttpDelete("{id:int}/reservations")]
    public async Task<IActionResult> CancelReservation(int id) =>
        ToActionResult(await _books.CancelReservationAsync(id, UserId));

    private IActionResult ToActionResult(ServiceResult result)
    {
        if (result.Page != null) return Ok(result.Page);

        var body = new
        {
            code = result.Code, message = result.Message, book = result.Book, errors = result.Errors,
            queuePosition = result.QueuePosition, warning = result.Warning, nextWaiting = result.NextWaiting
        };
        return result.Status switch
        {
            ResultStatus.Created => CreatedAtAction(nameof(Get), new { id = result.Book!.Id }, body),
            ResultStatus.Invalid => BadRequest(body),
            ResultStatus.NotFound => NotFound(body),
            ResultStatus.Conflict => Conflict(body),
            _ => Ok(body)
        };
    }
}
