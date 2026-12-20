using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Services;

public class BookService
{
    public const int MaxTitleLength = 255;
    public const int MaxAuthorLength = 255;
    public const int MaxGenreLength = 100;

    public const int LoanPeriodDays = 14;

    private readonly ILibraryStore _store;

    public BookService(ILibraryStore store) => _store = store;

    public async Task<ServiceResult> AddAsync(AddBookInput input)
    {
        var errors = Validate(input, out var isbn, out var isbnKey);
        if (errors.Count > 0) return Invalid(errors);

        var existing = await _store.FindActiveByIsbnKeyAsync(isbnKey);
        if (existing != null)
        {
            if (input.IncreaseCopies == null)
                return new(ResultStatus.Conflict, "isbn_exists",
                    "A book with this ISBN is already in the catalogue. Increase the number of copies?",
                    await ToResponseAsync(existing));

            if (input.IncreaseCopies == false)
                return new(ResultStatus.Ok, "nothing_saved", "Nothing was saved.", await ToResponseAsync(existing));

            existing.TotalCopies++;
            await _store.SaveAsync();
            return new(ResultStatus.Ok, "copies_increased", Book: await ToResponseAsync(existing));
        }

        var book = new Book();
        Apply(book, input, isbn, isbnKey);
        _store.Add(book);
        await _store.SaveAsync();
        return new(ResultStatus.Created, Book: await ToResponseAsync(book));
    }

    public async Task<ServiceResult> UpdateAsync(int id, BookInput input)
    {
        var book = await FindActiveAsync(id);
        if (book == null) return NotFound();

        var errors = Validate(input, out var isbn, out var isbnKey);
        if (errors.Count > 0) return Invalid(errors);

        var other = await _store.FindActiveByIsbnKeyAsync(isbnKey);
        if (other != null && other.Id != id)
            return Conflict("isbn_exists", "Another book already has this ISBN.");

        Apply(book, input, isbn, isbnKey);
        await _store.SaveAsync();
        return new(ResultStatus.Ok, Book: await ToResponseAsync(book));
    }

    public async Task<ServiceResult> DeleteAsync(int id, bool confirmed)
    {
        var book = await FindActiveAsync(id);
        if (book == null) return NotFound();

        if ((await _store.LoansAsync(id)).Any(l => l.ReturnedAt == null))
            return Conflict("book_borrowed", "The book cannot be deleted because it is currently borrowed.");

        if ((await _store.ActiveReservationsAsync(id)).Count > 0)
            return Conflict("book_reserved",
                "The book cannot be deleted because it has an active reservation or waiting list.");

        if (!confirmed)
            return Conflict("confirmation_required", "Deletion was not confirmed. The book was not deleted.");

        book.IsDeleted = true;
        await _store.SaveAsync();
        return new(ResultStatus.Ok);
    }

    public async Task<BookResponse?> GetAsync(int id)
    {
        var book = await FindActiveAsync(id);
        return book == null ? null : await ToResponseAsync(book);
    }

    /// <summary>Catalogue, search, filters and inventory. Deleted books are never included.</summary>
    public async Task<List<BookResponse>> ListAsync(BookQuery? query = null, bool onlyAvailable = false)
    {
        query ??= new BookQuery();
        var books = (await _store.ActiveBooksAsync()).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var text = query.Search.Trim();
            var digits = text.Replace("-", "").Replace(" ", "");
            books = books.Where(b => Contains(b.Title, text) || Contains(b.Author, text)
                                     || (digits.Length > 0 && Contains(b.Isbn, digits)));
        }
        if (!string.IsNullOrWhiteSpace(query.Author))
            books = books.Where(b => Contains(b.Author, query.Author.Trim()));
        if (!string.IsNullOrWhiteSpace(query.Genre))
            books = books.Where(b => string.Equals(b.Genre, query.Genre.Trim(), StringComparison.OrdinalIgnoreCase));
        if (query.Year != null)
            books = books.Where(b => b.Year == query.Year);

        var borrowed = (await _store.LoansAsync())
            .Where(l => l.ReturnedAt == null)
            .GroupBy(l => l.BookId)
            .ToDictionary(g => g.Key, g => g.Count());

        return books
            .Select(b => ToResponse(b, borrowed.GetValueOrDefault(b.Id)))
            .Where(b => !onlyAvailable || b.AvailableCopies > 0)
            .OrderBy(b => b.Title).ThenBy(b => b.Id)
            .ToList();
    }

    /// <summary>Loan history, also for deleted books. Null if the book never existed.</summary>
    public async Task<List<Loan>?> HistoryAsync(int bookId) =>
        await _store.FindBookAsync(bookId) == null
            ? null
            : (await _store.LoansAsync(bookId)).OrderBy(l => l.BorrowedAt).ToList();

    public async Task<ServiceResult> BorrowAsync(int bookId, string userId)
    {
        var book = await FindActiveAsync(bookId);
        if (book == null) return NotFound();

        var active = (await _store.LoansAsync(bookId)).Where(l => l.ReturnedAt == null).ToList();
        if (active.Any(l => l.UserId == userId))
            return Conflict("already_borrowed", "You already have this book.");

        var available = book.TotalCopies - active.Count;
        if (available <= 0) return Conflict("not_available", "No copy is available.");

        var queue = (await _store.ActiveReservationsAsync(bookId)).OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).ToList();
        var position = queue.FindIndex(r => r.UserId == userId);
        if ((position < 0 ? queue.Count : position) >= available)
            return Conflict("reserved_for_others", "The available copies are reserved for people ahead of you.");

        if (position >= 0) queue[position].IsActive = false;

        var borrowedAt = DateTime.UtcNow;
        _store.Add(new Loan
        {
            BookId = bookId,
            UserId = userId,
            BorrowedAt = borrowedAt,
            DueAt = borrowedAt.AddDays(LoanPeriodDays)
        });

        await _store.SaveAsync();
        return new(ResultStatus.Ok, Book: await ToResponseAsync(book));
    }

    public async Task<ServiceResult> ReturnAsync(int bookId, string userId)
    {
        var book = await FindActiveAsync(bookId);
        if (book == null) return NotFound();

        var loan = (await _store.LoansAsync(bookId)).FirstOrDefault(l => l.ReturnedAt == null && l.UserId == userId);
        if (loan == null) return Conflict("not_borrowed", "You have not borrowed this book.");

        loan.ReturnedAt = DateTime.UtcNow;
        await _store.SaveAsync();
        return new(ResultStatus.Ok, Book: await ToResponseAsync(book));
    }

    public async Task<ServiceResult> ReserveAsync(int bookId, string userId)
    {
        var book = await FindActiveAsync(bookId);
        if (book == null) return NotFound();

        if ((await _store.LoansAsync(bookId)).Any(l => l.ReturnedAt == null && l.UserId == userId))
            return Conflict("already_borrowed", "You already have this book.");
        if ((await _store.ActiveReservationsAsync(bookId)).Any(r => r.UserId == userId))
            return Conflict("already_reserved", "You have already reserved this book.");

        _store.Add(new Reservation { BookId = bookId, UserId = userId, CreatedAt = DateTime.UtcNow });
        await _store.SaveAsync();
        return new(ResultStatus.Ok, Book: await ToResponseAsync(book));
    }

    public async Task<ServiceResult> CancelReservationAsync(int bookId, string userId)
    {
        var book = await FindActiveAsync(bookId);
        if (book == null) return NotFound();

        var reservation = (await _store.ActiveReservationsAsync(bookId)).FirstOrDefault(r => r.UserId == userId);
        if (reservation == null) return Conflict("not_reserved", "You have no reservation for this book.");

        reservation.IsActive = false;
        await _store.SaveAsync();
        return new(ResultStatus.Ok, Book: await ToResponseAsync(book));
    }

    private static Dictionary<string, string> Validate(BookInput input, out string isbn, out string isbnKey)
    {
        var errors = new Dictionary<string, string>();

        Required("title", input.Title, MaxTitleLength);
        Required("author", input.Author, MaxAuthorLength);

        if (!Isbn.TryParse(input.Isbn, out isbn, out isbnKey))
            errors["isbn"] = isbn.Length == 0 ? "ISBN is required." : "ISBN is not a valid ISBN-10 or ISBN-13.";

        if (input.Genre?.Trim().Length > MaxGenreLength)
            errors["genre"] = $"Genre can have at most {MaxGenreLength} characters.";
        if (input.Year is { } year && (year < 1 || year > DateTime.UtcNow.Year + 1))
            errors["year"] = "Year is not valid.";

        return errors;

        void Required(string field, string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value)) errors[field] = $"The {field} is required.";
            else if (value.Trim().Length > max) errors[field] = $"The {field} can have at most {max} characters.";
        }
    }

    private static void Apply(Book book, BookInput input, string isbn, string isbnKey)
    {
        book.Title = input.Title!.Trim();
        book.Author = input.Author!.Trim();
        book.Isbn = isbn;
        book.IsbnKey = isbnKey;
        book.Genre = string.IsNullOrWhiteSpace(input.Genre) ? null : input.Genre.Trim();
        book.Year = input.Year;
    }

    private async Task<Book?> FindActiveAsync(int id)
    {
        var book = await _store.FindBookAsync(id);
        return book is { IsDeleted: false } ? book : null;
    }

    private async Task<BookResponse> ToResponseAsync(Book book) =>
        ToResponse(book, (await _store.LoansAsync(book.Id)).Count(l => l.ReturnedAt == null));

    private static BookResponse ToResponse(Book b, int borrowed) =>
        new(b.Id, b.Title, b.Author, b.Isbn, b.Genre, b.Year, b.TotalCopies, b.TotalCopies - borrowed);

    private static bool Contains(string value, string part) => value.Contains(part, StringComparison.OrdinalIgnoreCase);

    private static ServiceResult Invalid(Dictionary<string, string> errors) =>
        new(ResultStatus.Invalid, "validation_failed", "Some fields are not valid.", Errors: errors);

    private static ServiceResult NotFound() => new(ResultStatus.NotFound, "not_found", "Book not found.");

    private static ServiceResult Conflict(string code, string message) => new(ResultStatus.Conflict, code, message);
}
