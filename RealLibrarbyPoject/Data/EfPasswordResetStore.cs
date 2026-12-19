using Microsoft.AspNetCore.Identity;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Data;

/// <summary>Uses ASP.NET Identity to create and check reset tokens.</summary>
public class EfPasswordResetStore : IPasswordResetStore
{
    private readonly UserManager<IdentityUser> _users;

    public EfPasswordResetStore(UserManager<IdentityUser> users)
    {
        _users = users;
    }

    public async Task<string?> CreateResetTokenAsync(string email)
    {
        var user = await _users.FindByEmailAsync(email);
        if (user == null) return null;
        return await _users.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<ResetStoreResult> ResetPasswordAsync(string email, string token, string newPassword)
    {
        var user = await _users.FindByEmailAsync(email);
        if (user == null) return new ResetStoreResult(ResetOutcome.InvalidToken);

        var result = await _users.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded) return new ResetStoreResult(ResetOutcome.Success);

        // Expired, already used (the security stamp changes after a reset) or tampered tokens all report "InvalidToken".
        if (result.Errors.Any(e => e.Code == "InvalidToken"))
            return new ResetStoreResult(ResetOutcome.InvalidToken);

        return new ResetStoreResult(ResetOutcome.PasswordRejected,
            string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}