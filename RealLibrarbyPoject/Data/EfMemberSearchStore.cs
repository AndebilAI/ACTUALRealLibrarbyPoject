using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Data;

public class EfMemberSearchStore : IMemberSearchStore
{
    private readonly LibraryContext _db;

    public EfMemberSearchStore(LibraryContext db)
    {
        _db = db;
    }

    public async Task<List<MemberSummary>> SearchAsync(IReadOnlyList<string> words)
    {
        // The email lives in the Identity users table, so the member is joined to its user.
        var query =
            from m in _db.Members.AsNoTracking()
            join u in _db.Users.AsNoTracking() on m.UserId equals u.Id
            select new { Member = m, u.Email };

        foreach (var word in words)
        {
            var w = word;
            query = query.Where(x =>
                x.Member.FirstName.ToLower().Contains(w) ||
                x.Member.LastName.ToLower().Contains(w) ||
                (x.Email != null && x.Email.ToLower().Contains(w)));
        }

        var rows = await query
            .OrderBy(x => x.Member.LastName)
            .ThenBy(x => x.Member.FirstName)
            .ThenBy(x => x.Member.Id)
            .ToListAsync();

        return rows
            .Select(x => new MemberSummary(
                x.Member.Id, x.Member.MembershipNumber,
                x.Member.FirstName, x.Member.LastName, x.Email, x.Member.Phone))
            .ToList();
    }
}