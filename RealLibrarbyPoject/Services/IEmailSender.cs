namespace RealLibrarbyPoject.Services;

public record EmailMessage(string To, string Subject, string Body);

/// <summary>Sends an email. Unit tests replace it with a fake that remembers what was sent.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message);
}