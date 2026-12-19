using System.Collections.Concurrent;

namespace RealLibrarbyPoject.Services;

/// <summary>
/// There is no real mail server in this project. "Sending" an email writes it to the log
/// and keeps the last 100 in memory, so tests can read them.
/// </summary>
public class OutboxEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();
    private readonly ILogger<OutboxEmailSender> _logger;

    public OutboxEmailSender(ILogger<OutboxEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(EmailMessage message)
    {
        _logger.LogInformation("Email to {To} | {Subject} | {Body}", message.To, message.Subject, message.Body);
        _sent.Enqueue(message);
        while (_sent.Count > 100) _sent.TryDequeue(out _);
        return Task.CompletedTask;
    }

    public EmailMessage? LastTo(string to) =>
        _sent.LastOrDefault(m => string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase));
}