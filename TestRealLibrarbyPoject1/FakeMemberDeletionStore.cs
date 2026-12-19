using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>In-memory stand-in for the member deletion store.</summary>
public class FakeMemberDeletionStore : IMemberDeletionStore
{
    public Dictionary<int, MemberDeletionInfo> Members { get; } = new();
    public List<int> Deleted { get; } = new();

    public Task<MemberDeletionInfo?> FindAsync(int memberId) =>
        Task.FromResult<MemberDeletionInfo?>(Members.TryGetValue(memberId, out var info) ? info : null);

    public Task DeleteAsync(int memberId)
    {
        Members.Remove(memberId);
        Deleted.Add(memberId);
        return Task.CompletedTask;
    }
}