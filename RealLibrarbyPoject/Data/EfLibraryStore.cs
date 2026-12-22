using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Data;

public class EfLibraryStore : ILibraryStore
{
    private readonly LibraryContext _db;

    public EfLibraryStore(LibraryContext db) => _db = db;

    public Task<Book?> FindBookAsync(int id) => _db.Books.FirstOrDefaultAsync(b => b.Id == id);

    public Task<Book?> FindActiveByIsbnKeyAsync(string isbnKey) =>
        _db.Books.FirstOrDefaultAsync(b => !b.IsDeleted && b.IsbnKey == isbnKey);

    public Task<List<Book>> ActiveBooksAsync() => _db.Books.Where(b => !b.IsDeleted).ToListAsync();

    public Task<List<Loan>> LoansAsync(int? bookId = null) =>
        _db.Loans.Where(l => bookId == null || l.BookId == bookId).ToListAsync();

    public Task<List<Reservation>> ActiveReservationsAsync(int bookId) =>
        _db.Reservations.Where(r => r.BookId == bookId && r.IsActive).ToListAsync();

    public void Add(Book book) => _db.Books.Add(book);
    public void Add(Loan loan) => _db.Loans.Add(loan);
    public void Add(Reservation reservation) => _db.Reservations.Add(reservation);

    public async Task<Dictionary<string, UserInfo>> UsersAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        var users = await _db.Users.Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.Email }).ToListAsync();
        var members = (await _db.Members.Where(m => ids.Contains(m.UserId)).ToListAsync()).ToDictionary(m => m.UserId);

        return users.ToDictionary(u => u.Id, u =>
        {
            var email = u.Email ?? "";
            return members.TryGetValue(u.Id, out var m)
                ? new UserInfo(u.Id, email, $"{m.FirstName} {m.LastName}".Trim(), m.MembershipNumber)
                : new UserInfo(u.Id, email, email, null);
        });
    }

    public Task SaveAsync() => _db.SaveChangesAsync();
}
