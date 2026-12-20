namespace RealLibrarbyPoject.Services;

public record MemberSearchResult(
    ResultStatus Status,
    string Code,
    string Message,
    IReadOnlyList<MemberSummary> Members);

public class MemberSearchService
{
    public const int MaxSearchLength = 100;

    private readonly IMemberSearchStore _store;

    public MemberSearchService(IMemberSearchStore store)
    {
        _store = store;
    }

    public async Task<MemberSearchResult> SearchAsync(string? search)
    {
        var text = search?.Trim() ?? "";
        if (text.Length > MaxSearchLength)
            return new MemberSearchResult(ResultStatus.Invalid, "validation_failed",
                $"The search text can have at most {MaxSearchLength} characters.", new List<MemberSummary>());

        // "Jan  Nov" -> ["jan", "nov"]; every word has to match somewhere.
        var words = text.ToLowerInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        var members = await _store.SearchAsync(words);

        return members.Count == 0
            ? new MemberSearchResult(ResultStatus.Ok, "no_members_found", "No members found.", members)
            : new MemberSearchResult(ResultStatus.Ok, "members_found", $"{members.Count} member(s) found.", members);
    }
}