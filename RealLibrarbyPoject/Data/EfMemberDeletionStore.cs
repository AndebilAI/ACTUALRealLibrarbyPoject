using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Data;

public class EfMemberDeletionStore : IMemberDeletionStore
{
    private readonly LibraryContext _db;
    private readonly UserManager<IdentityUser> _users;

    public EfMemberDeletionStore(LibraryContext db, UserManager<IdentityUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<MemberDeletionInfo?> FindAsync(int memberId)
    {
        var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId);
        if (member == null) return null;

        var user = await _users.FindByIdAsync(member.UserId);
        var isLibrarian = user != null && await _users.IsInRoleAsync(user, Roles.Librarian);

        var openLoans = await _db.Loans.CountAsync(l => l.UserId == member.UserId && l.ReturnedAt == null);
        var activeReservations = await _db.Reservations.CountAsync(r => r.UserId == member.UserId && r.IsActive);

        var now = DateTime.UtcNow;
        var overdueLoans = await _db.Loans.CountAsync(l =>
            l.UserId == member.UserId && l.ReturnedAt == null && l.DueAt != null && l.DueAt < now);

        return new MemberDeletionInfo(member.Id, isLibrarian, openLoans, activeReservations, overdueLoans);
    }

    public async Task DeleteAsync(int memberId)
    {
        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member == null) return;

        // All or nothing: either the member, the account and the reservations change together, or nothing does.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Waiting-list positions are computed from the active reservations, so cancelling these
        // automatically moves everyone behind this member up by one.
        var reservations = await _db.Reservations
            .Where(r => r.UserId == member.UserId && r.IsActive)
            .ToListAsync();
        foreach (var reservation in reservations) reservation.IsActive = false;

        _db.Members.Remove(member);
        await _db.SaveChangesAsync();

        // The loan history is not touched: it only stores the user id, so it survives the deletion.
        var user = await _users.FindByIdAsync(member.UserId);
        if (user != null) await _users.DeleteAsync(user);

        await transaction.CommitAsync();
    }
}