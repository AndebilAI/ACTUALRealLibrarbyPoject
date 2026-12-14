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

    public Task SaveAsync() => _db.SaveChangesAsync();
}
