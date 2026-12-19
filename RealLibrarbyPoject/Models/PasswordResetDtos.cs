namespace RealLibrarbyPoject.Models;

// Properties are nullable on purpose: PasswordResetService validates them and returns its own messages.
public class ForgotPasswordInput
{
    public string? Email { get; set; }
}

public class ResetPasswordInput
{
    public string? Email { get; set; }
    public string? Token { get; set; }
    public string? NewPassword { get; set; }
}