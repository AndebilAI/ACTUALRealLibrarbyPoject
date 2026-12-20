namespace RealLibrarbyPoject.Services;

public record MemberSummary(
    int Id,
    string MembershipNumber,
    string FirstName,
    string LastName,
    string? Email,
    string? Phone);

public interface IMemberSearchStore
{
    /// <summary>
    /// Returns the members that match ALL the given words (lower case). Each word must be part of
    /// the first name, last name or email. An empty list of words returns every member.
    /// </summary>
    Task<List<MemberSummary>> SearchAsync(IReadOnlyList<string> words);
}