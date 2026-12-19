using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>In-memory stand-in for the Identity token store.</summary>
public class FakePasswordResetStore : IPasswordResetStore
{
    /// <summary>Emails that have an account.</summary>
    public HashSet<string> Accounts { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The token handed out by CreateResetTokenAsync.</summary>
    public string TokenToIssue { get; set; } = "token-123";

    /// <summary>The only token ResetPasswordAsync accepts. It becomes null after one successful reset (a used link).</summary>
    public string? ValidToken { get; set; } = "token-123";

    /// <summary>When set, the new password is rejected with this message.</summary>
    public string? RejectPasswordWith { get; set; }

    public List<(string Email, string Token, string Password)> Resets { get; } = new();

    public Task<string?> CreateResetTokenAsync(string email) =>
        Task.FromResult<string?>(Accounts.Contains(email) ? TokenToIssue : null);

    public Task<ResetStoreResult> ResetPasswordAsync(string email, string token, string newPassword)
    {
        if (!Accounts.Contains(email) || ValidToken == null || token != ValidToken)
            return Task.FromResult(new ResetStoreResult(ResetOutcome.InvalidToken));

        if (RejectPasswordWith != null)
            return Task.FromResult(new ResetStoreResult(ResetOutcome.PasswordRejected, RejectPasswordWith));

        Resets.Add((email, token, newPassword));
        ValidToken = null;
        return Task.FromResult(new ResetStoreResult(ResetOutcome.Success));
    }
}