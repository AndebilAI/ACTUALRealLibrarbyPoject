using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Services;

public class BookService
{
    public const int MaxTitleLength = 255;
    public const int MaxAuthorLength = 255;
    public const int MaxGenreLength = 100;
    public const int MaxPageSize = 100;

    public const int LoanPeriodDays = 14;

    private readonly ILibraryStore _store;

    private readonly IEmailSender? _mail;
    private readonly TimeProvider _time;

    public BookService(ILibraryStore store, IEmailSender? mail = null, TimeProvider? time = null)
    {
        _store = store;
        _mail = mail;
        _time = time ?? TimeProvider.System;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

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

        // Search looks in title and author, ignoring case and accents. ISBN has its own lookup (FindByIsbnAsync).
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var needle = SearchText.Fold(query.Search.Trim());
            books = books.Where(b => SearchText.Fold(b.Title).Contains(needle)
                                     || SearchText.Fold(b.Author).Contains(needle));
        }
        if (!string.IsNullOrWhiteSpace(query.Author))
        {
            var author = SearchText.Fold(query.Author.Trim());
            books = books.Where(b => SearchText.Fold(b.Author).Contains(author));
        }
        if (!string.IsNullOrWhiteSpace(query.Genre))
        {
            var genre = SearchText.Fold(query.Genre.Trim());
            books = books.Where(b => SearchText.Fold(b.Genre) == genre);
        }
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

    /// <summary>One page of the catalogue, search results or inventory.</summary>
    public async Task<ServiceResult> PageAsync(BookQuery? query = null, bool onlyAvailable = false)
    {
        query ??= new BookQuery();

        var errors = new Dictionary<string, string>();
        if (query.Page < 1) errors["page"] = "The page number must be 1 or more.";
        if (query.PageSize < 1 || query.PageSize > MaxPageSize)
            errors["pageSize"] = $"The page size must be between 1 and {MaxPageSize}.";
        if (errors.Count > 0)
            return new(ResultStatus.Invalid, "invalid_paging", "The page or page size is not valid.", Errors: errors);

        var all = await ListAsync(query, onlyAvailable);
        var totalPages = (all.Count + query.PageSize - 1) / query.PageSize;
        var lastPage = Math.Max(1, totalPages);

        if (query.Page > lastPage)
        {
            var message = $"Page {query.Page} does not exist. The last page is {lastPage}.";
            return new(ResultStatus.Invalid, "page_out_of_range", message,
                Errors: new Dictionary<string, string> { ["page"] = message });
        }

        var items = all.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();

        string? note = null;
        if (all.Count == 0)
        {
            var filtered = !string.IsNullOrWhiteSpace(query.Search) || !string.IsNullOrWhiteSpace(query.Author)
                           || !string.IsNullOrWhiteSpace(query.Genre) || query.Year != null;
            // Books match the filter but all copies are out: say so, rather than "no match".
            var matchesExist = filtered && onlyAvailable && (await ListAsync(query)).Count > 0;
            note = matchesExist ? "No books are currently available."
                 : filtered ? "No books match your search."
                 : onlyAvailable ? "No books are currently available."
                 : "There are no books in the catalogue.";
        }

        return new(ResultStatus.Ok, Page: new PagedBooks(
            items, query.Page, query.PageSize, all.Count, totalPages, 1, lastPage,
            HasPrevious: query.Page > 1, HasNext: query.Page < lastPage, Message: note));
    }

    /// <summary>Finds the one book with this ISBN. ISBN-10 and ISBN-13 of the same edition find the same book.</summary>
    public async Task<ServiceResult> FindByIsbnAsync(string? input)
    {
        var problem = Isbn.Check(input, out var isbn, out var isbn13);
        if (problem != IsbnProblem.None)
        {
            var message = IsbnMessage(problem);
            var code = problem switch
            {
                IsbnProblem.Empty => "isbn_required",
                IsbnProblem.BadCheckDigit => "isbn_check_digit",
                _ => "isbn_invalid"
            };
            return new(ResultStatus.Invalid, code, message,
                Errors: new Dictionary<string, string> { ["isbn"] = message });
        }

        var book = await _store.FindActiveByIsbnKeyAsync(isbn13);
        return book == null
            ? new(ResultStatus.NotFound, "isbn_not_found", $"No book with ISBN {isbn} was found.")
            : new(ResultStatus.Ok, Book: await ToResponseAsync(book));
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

        var borrowedAt = Now;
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

        var now = Now;
        loan.ReturnedAt = now;
        await _store.SaveAsync();

        var daysLate = DaysLate(DueDate(loan), now);
        var message = daysLate > 0
            ? $"The book was returned {daysLate} day(s) after the due date."
            : "The book was returned on time.";

        // Whoever is first on the waiting list should be told the copy is free again.
        var first = (await _store.ActiveReservationsAsync(bookId))
            .OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).FirstOrDefault();
        string? warning = null;
        WaitingMember? next = null;
        if (first != null)
        {
            var info = (await _store.UsersAsync([first.UserId])).GetValueOrDefault(first.UserId);
            next = new WaitingMember(info?.Name ?? first.UserId, info?.MembershipNumber);
            warning = $"{next.Name} is first on the waiting list for this book.";
        }

        return new(ResultStatus.Ok, daysLate > 0 ? "returned_late" : "returned", message,
            await ToResponseAsync(book), Warning: warning, NextWaiting: next);
    }

    public async Task<ServiceResult> ReserveAsync(int bookId, string userId)
    {
        var book = await FindActiveAsync(bookId);
        if (book == null) return NotFound();

        var active = (await _store.LoansAsync(bookId)).Where(l => l.ReturnedAt == null).ToList();
        if (active.Any(l => l.UserId == userId))
            return Conflict("already_borrowed", "You already have this book.");

        var queue = (await _store.ActiveReservationsAsync(bookId)).OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).ToList();
        if (queue.Any(r => r.UserId == userId))
            return Conflict("already_reserved", "You have already reserved this book.");

        // A copy that someone could borrow right now means there is nothing to wait for.
        if (book.TotalCopies - active.Count > queue.Count)
            return Conflict("copy_available", "A copy of this book is available. Borrow it instead of reserving it.");

        _store.Add(new Reservation { BookId = bookId, UserId = userId, CreatedAt = Now });
        await _store.SaveAsync();

        var position = queue.Count + 1;
        var message = $"Reservation confirmed for \"{book.Title}\". You are number {position} on the waiting list.";
        await TrySendAsync(userId, $"Reservation confirmed: {book.Title}", message);
        return new(ResultStatus.Ok, "reserved", message, await ToResponseAsync(book), QueuePosition: position);
    }

    private async Task TrySendAsync(string userId, string subject, string body)
    {
        if (_mail == null) return;
        try
        {
            var info = (await _store.UsersAsync([userId])).GetValueOrDefault(userId);
            if (info == null || string.IsNullOrWhiteSpace(info.Email)) return;
            await _mail.SendAsync(new EmailMessage(info.Email, subject, body));
        }
        catch
        {
            // The reservation is saved; a failed email must not undo it.
        }
    }

    // ---------- loan register, extensions, overdue ----------

    private static DateTime DueDate(Loan loan) => loan.DueAt ?? loan.BorrowedAt.AddDays(LoanPeriodDays);

    /// <summary>Whole calendar days after the due date. Due today is 0, due yesterday is 1.</summary>
    private static int DaysLate(DateTime due, DateTime now) => Math.Max(0, (now.Date - due.Date).Days);

    private async Task<List<LoanItem>> LoanItemsAsync(IEnumerable<Loan> loans)
    {
        var list = loans.ToList();
        var now = Now;
        var books = (await _store.ActiveBooksAsync()).ToDictionary(b => b.Id);
        var users = await _store.UsersAsync(list.Select(l => l.UserId));

        var items = new List<LoanItem>();
        foreach (var l in list)
        {
            var book = books.GetValueOrDefault(l.BookId) ?? await _store.FindBookAsync(l.BookId);
            var user = users.GetValueOrDefault(l.UserId);
            var due = DueDate(l);
            items.Add(new LoanItem(l.Id, l.BookId, book?.Title ?? "", book?.Author ?? "", book?.Isbn ?? "",
                user?.Name ?? l.UserId, user?.MembershipNumber, user?.Email ?? "",
                l.BorrowedAt, due, DaysLate(due, now)));
        }
        return items;
    }

    /// <summary>Everything that is borrowed right now, oldest loan first.</summary>
    public async Task<LoanList> CurrentLoansAsync()
    {
        var loans = (await _store.LoansAsync()).Where(l => l.ReturnedAt == null)
            .OrderBy(l => l.BorrowedAt).ThenBy(l => l.Id);
        var items = await LoanItemsAsync(loans);
        return new LoanList(items, items.Count, items.Count == 0 ? "There are no current loans." : null);
    }

    /// <summary>Loans past their due date, longest overdue first.</summary>
    public async Task<LoanList> OverdueLoansAsync()
    {
        var loans = (await _store.LoansAsync()).Where(l => l.ReturnedAt == null);
        var items = (await LoanItemsAsync(loans)).Where(i => i.DaysLate > 0)
            .OrderByDescending(i => i.DaysLate).ThenBy(i => i.DueAt).ThenBy(i => i.LoanId).ToList();
        return new LoanList(items, items.Count, items.Count == 0 ? "There are no overdue loans." : null);
    }

    /// <summary>Adds the normal loan period. An overdue loan is extended from today, so it stops being overdue.</summary>
    public async Task<ServiceResult> ExtendLoanAsync(int loanId)
    {
        var loan = (await _store.LoansAsync()).FirstOrDefault(l => l.Id == loanId);
        if (loan == null)
            return new(ResultStatus.NotFound, "loan_not_found", "This loan does not exist.");
        if (loan.ReturnedAt != null)
            return Conflict("loan_returned", "This loan has already been returned, so it cannot be extended.");

        var now = Now;
        var due = DueDate(loan);
        loan.DueAt = (due > now ? due : now).AddDays(LoanPeriodDays);
        await _store.SaveAsync();

        var item = (await LoanItemsAsync([loan]))[0];
        return new(ResultStatus.Ok, "extended", $"The loan was extended. The new due date is {item.DueAt:yyyy-MM-dd}.", Loan: item);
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

        var problem = Isbn.Check(input.Isbn, out isbn, out isbnKey);
        if (problem != IsbnProblem.None) errors["isbn"] = IsbnMessage(problem);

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

    private static string IsbnMessage(IsbnProblem problem) => problem switch
    {
        IsbnProblem.Empty => "ISBN is required.",
        IsbnProblem.BadCheckDigit => "The ISBN has a wrong check digit. Check the number and try again.",
        _ => "The ISBN is not valid. Enter 10 or 13 digits (an ISBN-10 may end with X); hyphens and spaces are allowed."
    };

    private static ServiceResult Invalid(Dictionary<string, string> errors) =>
        new(ResultStatus.Invalid, "validation_failed", "Some fields are not valid.", Errors: errors);

    private static ServiceResult NotFound() => new(ResultStatus.NotFound, "not_found", "Book not found.");

    private static ServiceResult Conflict(string code, string message) => new(ResultStatus.Conflict, code, message);
}
