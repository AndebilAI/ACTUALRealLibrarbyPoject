using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>In-memory replacement for the member table and the login accounts.</summary>
public class FakeMemberStore : IMemberStore
{
    /// <summary>Login accounts: email (case-insensitive, like Identity) to user id.</summary>
    public Dictionary<string, string> Accounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<Member> Members { get; } = [];
    public int SaveCount { get; private set; }

    public Task<bool> EmailExistsAsync(string email) => Task.FromResult(Accounts.ContainsKey(email));

    public Task<(string? UserId, string? Error)> CreateAccountAsync(string email, string password)
    {
        var userId = Guid.NewGuid().ToString();
        Accounts[email] = userId;
        return Task.FromResult<(string? UserId, string? Error)>((userId, null));
    }

    public Task<Member?> FindMemberAsync(int id) =>
        Task.FromResult(Members.FirstOrDefault(m => m.Id == id));

    public Task<string?> EmailOfAsync(string userId) =>
        Task.FromResult<string?>(Accounts.FirstOrDefault(a => a.Value == userId).Key);

    public void Add(Member member) { member.Id = Members.Count + 1; Members.Add(member); }

    public Task SaveAsync() { SaveCount++; return Task.CompletedTask; }
}