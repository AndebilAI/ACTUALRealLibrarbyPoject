using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Services;

/// <summary>Database access used by BookService. Unit tests replace it with an in-memory version.</summary>
public interface ILibraryStore
{
    /// <summary>Returns the book even if it is deleted.</summary>
    Task<Book?> FindBookAsync(int id);
    Task<Book?> FindActiveByIsbnKeyAsync(string isbnKey);
    Task<List<Book>> ActiveBooksAsync();
    Task<List<Loan>> LoansAsync(int? bookId = null);
    Task<List<Reservation>> ActiveReservationsAsync(int bookId);
    void Add(Book book);
    void Add(Loan loan);
    void Add(Reservation reservation);
    Task SaveAsync();

    /// <summary>Name, email and membership number for these login accounts (accounts that do not exist are left out).</summary>
    Task<Dictionary<string, UserInfo>> UsersAsync(IEnumerable<string> userIds);
}
