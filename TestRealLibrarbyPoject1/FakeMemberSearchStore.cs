using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>In-memory stand-in for the search store. It also records which words it was asked for.</summary>
public class FakeMemberSearchStore : IMemberSearchStore
{
    public List<MemberSummary> Members { get; } = new();
    public List<IReadOnlyList<string>> Calls { get; } = new();

    public Task<List<MemberSummary>> SearchAsync(IReadOnlyList<string> words)
    {
        Calls.Add(words);
        var found = Members.Where(m => words.All(w => Matches(m, w))).ToList();
        return Task.FromResult(found);
    }

    private static bool Matches(MemberSummary m, string word) =>
        m.FirstName.ToLower().Contains(word)
        || m.LastName.ToLower().Contains(word)
        || (m.Email != null && m.Email.ToLower().Contains(word));
}