using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Data;

public class EfMemberStore : IMemberStore
{
    private readonly LibraryContext _db;
    private readonly UserManager<IdentityUser> _users;

    public EfMemberStore(LibraryContext db, UserManager<IdentityUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<bool> EmailExistsAsync(string email) =>
        await _users.FindByEmailAsync(email) != null;

    public async Task<(string? UserId, string? Error)> CreateAccountAsync(string email, string password)
    {
        var user = new IdentityUser { UserName = email, Email = email };
        var result = await _users.CreateAsync(user, password);
        return result.Succeeded
            ? (user.Id, null)
            : (null, string.Join(" ", result.Errors.Select(e => e.Description)));
    }

    public Task<Member?> FindMemberAsync(int id) =>
        _db.Members.FirstOrDefaultAsync(m => m.Id == id);

    public async Task<string?> EmailOfAsync(string userId) =>
        (await _users.FindByIdAsync(userId))?.Email;

    public void Add(Member member) => _db.Members.Add(member);

    public Task SaveAsync() => _db.SaveChangesAsync();
}