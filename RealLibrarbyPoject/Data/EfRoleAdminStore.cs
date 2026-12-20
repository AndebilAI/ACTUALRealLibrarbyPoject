using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Data;

public class EfRoleAdminStore : IRoleAdminStore
{
    private readonly LibraryContext _db;
    private readonly UserManager<IdentityUser> _users;

    public EfRoleAdminStore(LibraryContext db, UserManager<IdentityUser> users)
    {
        _db = db;
        _users = users;
    }

    public Task<List<string>> RoleNamesAsync() =>
        _db.Roles.AsNoTracking().Select(r => r.Name!).OrderBy(n => n).ToListAsync();

    public async Task<List<UserRoleInfo>> ListUsersAsync(string? emailContains)
    {
        var query = _db.Users.AsNoTracking();
        if (emailContains != null)
            query = query.Where(u => u.Email != null && u.Email.ToLower().Contains(emailContains));

        var users = await query
            .OrderBy(u => u.Email)
            .Take(200)
            .Select(u => new { u.Id, u.Email })
            .ToListAsync();

        var ids = users.Select(u => u.Id).ToList();
        var roleRows = await (
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where ids.Contains(ur.UserId)
            select new { ur.UserId, r.Name }).ToListAsync();

        return users
            .Select(u => new UserRoleInfo(u.Id, u.Email,
                Roles.Highest(roleRows.Where(x => x.UserId == u.Id).Select(x => x.Name!))))
            .ToList();
    }

    public async Task<UserRoleInfo?> FindUserAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return null;

        var roles = await _users.GetRolesAsync(user);
        return new UserRoleInfo(user.Id, user.Email, Roles.Highest(roles));
    }

    public async Task SetRoleAsync(string userId, string role)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return;

        var wanted = role == Roles.Administrator
            ? new[] { Roles.Administrator, Roles.Librarian }
            : new[] { role };
        var current = await _users.GetRolesAsync(user);

        // All or nothing: if a step fails, the exception rolls the whole change back.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var remove = current.Except(wanted).ToList();
        if (remove.Count > 0) EnsureSucceeded(await _users.RemoveFromRolesAsync(user, remove));

        var add = wanted.Except(current).ToList();
        if (add.Count > 0) EnsureSucceeded(await _users.AddToRolesAsync(user, add));

        await transaction.CommitAsync();
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}