namespace RealLibrarbyPoject.Services;

public enum ResetOutcome { Success, InvalidToken, PasswordRejected }

public record ResetStoreResult(ResetOutcome Outcome, string? Detail = null);

/// <summary>Account access used by PasswordResetService. Unit tests replace it with an in-memory version.</summary>
public interface IPasswordResetStore
{
    /// <summary>Creates a reset token for the account with this email, or returns null if there is no such account.</summary>
    Task<string?> CreateResetTokenAsync(string email);

    /// <summary>Sets a new password if the token is valid for that account.</summary>
    Task<ResetStoreResult> ResetPasswordAsync(string email, string token, string newPassword);
}