using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

/// <summary>Remembers every email instead of sending it.</summary>
public class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = new();

    public Task SendAsync(EmailMessage message)
    {
        Sent.Add(message);
        return Task.CompletedTask;
    }
}