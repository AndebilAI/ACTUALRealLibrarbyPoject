using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Data;

public class EfAccountStore : IAccountStore
{
    private readonly LibraryContext _db;

    public EfAccountStore(LibraryContext db)
    {
        _db = db;
    }

    public async Task<AccountData?> FindAsync(string userId)
    {
        var row = await (
            from m in _db.Members.AsNoTracking()
            join u in _db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.UserId == userId
            select new { Member = m, u.Email }).FirstOrDefaultAsync();

        if (row == null) return null;

        var member = new MemberSummary(row.Member.Id, row.Member.MembershipNumber,
            row.Member.FirstName, row.Member.LastName, row.Email, row.Member.Phone);

        // All loans of this user, including books that were deleted from the catalogue later.
        var loans = await (
            from l in _db.Loans.AsNoTracking()
            join b in _db.Books.AsNoTracking() on l.BookId equals b.Id
            where l.UserId == userId
            orderby l.BorrowedAt, l.Id
            select new LoanRow(l.Id, l.BookId, b.Title, b.Author, l.BorrowedAt, l.DueAt, l.ReturnedAt)).ToListAsync();

        var mine = await (
            from r in _db.Reservations.AsNoTracking()
            join b in _db.Books.AsNoTracking() on r.BookId equals b.Id
            where r.UserId == userId && r.IsActive
            select new { r.Id, r.BookId, r.CreatedAt, b.Title, b.Author }).ToListAsync();

        // The waiting list of a book is its active reservations, oldest first (same rule as BookService).
        var bookIds = mine.Select(r => r.BookId).Distinct().ToList();
        var queues = await _db.Reservations.AsNoTracking()
            .Where(r => r.IsActive && bookIds.Contains(r.BookId))
            .Select(r => new { r.Id, r.BookId, r.CreatedAt })
            .ToListAsync();

        var reservations = mine
            .OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            .Select(r => new ReservationRow(r.BookId, r.Title, r.Author, r.CreatedAt,
                Position: 1 + queues.Count(q => q.BookId == r.BookId
                    && (q.CreatedAt < r.CreatedAt || (q.CreatedAt == r.CreatedAt && q.Id < r.Id)))))
            .ToList();

        return new AccountData(member, loans, reservations);
    }
}