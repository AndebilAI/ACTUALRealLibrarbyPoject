using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Data;

public class EfMemberEditStore : IMemberEditStore
{
    private readonly LibraryContext _db;
    private readonly UserManager<IdentityUser> _users;

    public EfMemberEditStore(LibraryContext db, UserManager<IdentityUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<MemberSummary?> FindAsync(int memberId)
    {
        var row = await (
            from m in _db.Members.AsNoTracking()
            join u in _db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.Id == memberId
            select new { Member = m, u.Email }).FirstOrDefaultAsync();

        return row == null
            ? null
            : new MemberSummary(row.Member.Id, row.Member.MembershipNumber,
                row.Member.FirstName, row.Member.LastName, row.Email, row.Member.Phone);
    }

    public async Task<bool> EmailTakenByOtherAsync(int memberId, string email)
    {
        var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId);
        if (member == null) return false;

        // FindByEmailAsync compares normalised (upper-case) emails, so "A@x.com" and "a@x.com" are the same.
        var owner = await _users.FindByEmailAsync(email);
        return owner != null && owner.Id != member.UserId;
    }

    public async Task<EditStoreResult> UpdateAsync(int memberId, string firstName, string lastName, string email, string? phone)
    {
        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member == null) return new EditStoreResult(null, "There is no member with this id.");

        var user = await _users.FindByIdAsync(member.UserId);

        // All or nothing: the member data and the login email are saved together.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        member.FirstName = firstName;
        member.LastName = lastName;
        member.Phone = phone;
        await _db.SaveChangesAsync();

        if (user != null && !string.Equals(user.Email, email, StringComparison.Ordinal))
        {
            var result = await _users.SetEmailAsync(user, email);
            if (result.Succeeded) result = await _users.SetUserNameAsync(user, email);

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                return new EditStoreResult(null, string.Join(" ", result.Errors.Select(e => e.Description)));
            }
        }

        await transaction.CommitAsync();

        return new EditStoreResult(new MemberSummary(
            member.Id, member.MembershipNumber, member.FirstName, member.LastName, user?.Email ?? email, member.Phone));
    }
}