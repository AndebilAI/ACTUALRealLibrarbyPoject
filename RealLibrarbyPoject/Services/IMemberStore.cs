using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Services;

/// <summary>Database and account access used by MemberService. Unit tests replace it with an in-memory version.</summary>
public interface IMemberStore
{
    /// <summary>True if a login account with this email exists (upper/lower case does not matter).</summary>
    Task<bool> EmailExistsAsync(string email);

    /// <summary>Creates the login account. Returns its id, or an error text if it could not be created.</summary>
    Task<(string? UserId, string? Error)> CreateAccountAsync(string email, string password);

    Task<Member?> FindMemberAsync(int id);
    Task<string?> EmailOfAsync(string userId);
    void Add(Member member);
    Task SaveAsync();
}