using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>In-memory stand-in for the member edit store.</summary>
public class FakeMemberEditStore : IMemberEditStore
{
    public Dictionary<int, MemberSummary> Members { get; } = new();
    public int UpdateCalls { get; private set; }

    /// <summary>When set, UpdateAsync refuses the email with this message and saves nothing.</summary>
    public string? RefuseEmailWith { get; set; }

    public Task<MemberSummary?> FindAsync(int memberId) =>
        Task.FromResult<MemberSummary?>(Members.TryGetValue(memberId, out var member) ? member : null);

    public Task<bool> EmailTakenByOtherAsync(int memberId, string email) =>
        Task.FromResult(Members.Values.Any(m =>
            m.Id != memberId && string.Equals(m.Email, email, StringComparison.OrdinalIgnoreCase)));

    public Task<EditStoreResult> UpdateAsync(int memberId, string firstName, string lastName, string email, string? phone)
    {
        UpdateCalls++;
        if (RefuseEmailWith != null)
            return Task.FromResult(new EditStoreResult(null, RefuseEmailWith));

        var saved = Members[memberId] with { FirstName = firstName, LastName = lastName, Email = email, Phone = phone };
        Members[memberId] = saved;
        return Task.FromResult(new EditStoreResult(saved));
    }
}