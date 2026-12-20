using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>In-memory stand-in for the account store, keyed by user id.</summary>
public class FakeAccountStore : IAccountStore
{
    public Dictionary<string, AccountData> Accounts { get; } = new();

    public Task<AccountData?> FindAsync(string userId) =>
        Task.FromResult<AccountData?>(Accounts.TryGetValue(userId, out var data) ? data : null);
}