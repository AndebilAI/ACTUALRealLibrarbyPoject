using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>In-memory replacement for the database.</summary>
public class FakeLibraryStore : ILibraryStore
{
    public List<Book> Books { get; } = [];
    public List<Loan> Loans { get; } = [];
    public List<Reservation> Reservations { get; } = [];
    public Dictionary<string, UserInfo> Users { get; } = new();
    public int SaveCount { get; private set; }

    public Task<Book?> FindBookAsync(int id) => Task.FromResult(Books.FirstOrDefault(b => b.Id == id));

    public Task<Book?> FindActiveByIsbnKeyAsync(string isbnKey) =>
        Task.FromResult(Books.FirstOrDefault(b => !b.IsDeleted && b.IsbnKey == isbnKey));

    public Task<List<Book>> ActiveBooksAsync() => Task.FromResult(Books.Where(b => !b.IsDeleted).ToList());

    public Task<List<Loan>> LoansAsync(int? bookId = null) =>
        Task.FromResult(Loans.Where(l => bookId == null || l.BookId == bookId).ToList());

    public Task<List<Reservation>> ActiveReservationsAsync(int bookId) =>
        Task.FromResult(Reservations.Where(r => r.BookId == bookId && r.IsActive).ToList());

    public void Add(Book book) { book.Id = Books.Count + 1; Books.Add(book); }
    public void Add(Loan loan) { loan.Id = Loans.Count + 1; Loans.Add(loan); }
    public void Add(Reservation reservation) { reservation.Id = Reservations.Count + 1; Reservations.Add(reservation); }

    public Task<Dictionary<string, UserInfo>> UsersAsync(IEnumerable<string> userIds) =>
        Task.FromResult(userIds.Distinct().Where(Users.ContainsKey).ToDictionary(id => id, id => Users[id]));

    public Task SaveAsync() { SaveCount++; return Task.CompletedTask; }
}
