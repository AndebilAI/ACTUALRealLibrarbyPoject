using System.Text.RegularExpressions;
using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Services;

public class PasswordResetService
{
    // something@domain.tld: no spaces, exactly one @, and at least one dot inside the domain
    private static readonly Regex EmailPattern =
        new(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$", RegexOptions.Compiled);

    private const int MaxEmailLength = 256;

    private readonly IPasswordResetStore _store;
    private readonly IEmailSender _email;

    public PasswordResetService(IPasswordResetStore store, IEmailSender email)
    {
        _store = store;
        _email = email;
    }

    /// <summary>
    /// Answers the same way for every valid address, so nobody can find out which emails have an account.
    /// The email is only sent when the account exists.
    /// </summary>
    public async Task<AccountResult> RequestResetAsync(ForgotPasswordInput input, string linkBase)
    {
        var email = input.Email?.Trim() ?? "";
        var emailError = CheckEmail(email);
        if (emailError != null)
            return Invalid("validation_failed", "The email is not valid.",
                new Dictionary<string, string> { ["email"] = emailError });

        var token = await _store.CreateResetTokenAsync(email);
        if (token != null)
        {
            var link = $"{linkBase}/reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
            await _email.SendAsync(new EmailMessage(email, "Reset your password",
                $"Use this link to choose a new password: {link}"));
        }

        return new AccountResult(ResultStatus.Ok, "reset_link_sent",
            "If an account with this email exists, a reset link has been sent.");
    }

    public async Task<AccountResult> ResetAsync(ResetPasswordInput input)
    {
        var email = input.Email?.Trim() ?? "";
        var token = input.Token?.Trim() ?? "";
        var newPassword = input.NewPassword ?? "";

        var errors = new Dictionary<string, string>();
        var emailError = CheckEmail(email);
        if (emailError != null) errors["email"] = emailError;
        if (token.Length == 0) errors["token"] = "The reset token is required.";
        if (newPassword.Length == 0) errors["newPassword"] = "The new password is required.";
        if (errors.Count > 0)
            return Invalid("validation_failed", "The data is not valid.", errors);

        var result = await _store.ResetPasswordAsync(email, token, newPassword);

        return result.Outcome switch
        {
            ResetOutcome.Success =>
                new AccountResult(ResultStatus.Ok, "password_reset", "The password has been changed."),
            ResetOutcome.InvalidToken =>
                Invalid("invalid_token", "The reset link is invalid, has expired or was already used."),
            _ =>
                Invalid("password_rejected", result.Detail ?? "The new password is not accepted.",
                    new Dictionary<string, string> { ["newPassword"] = result.Detail ?? "The new password is not accepted." })
        };
    }

    private static string? CheckEmail(string email) =>
        email.Length == 0 ? "Email is required."
        : email.Length > MaxEmailLength || !EmailPattern.IsMatch(email) ? "Email is not valid."
        : null;

    private static AccountResult Invalid(string code, string message, IReadOnlyDictionary<string, string>? errors = null) =>
        new(ResultStatus.Invalid, code, message, errors);
}