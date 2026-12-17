namespace HotelManagement.Infrastructure;

// The email gateway: request/reply. The idempotency key (the booking's id) keeps a mailer that stops between
// sending and recording from emailing the guest twice
public interface IEmailGateway
{
    Task<EmailReply> SendEmail(EmailMessage message, CancellationToken cancellation);
}

public record EmailMessage(string To, string Subject, string Body, Guid IdempotencyKey);

public record EmailReply(bool Accepted, string? MessageId);

// The running app writes the email to its log and accepts it
public class LoggingEmailGateway(ILogger<LoggingEmailGateway> logger) : IEmailGateway
{
    public Task<EmailReply> SendEmail(EmailMessage message, CancellationToken cancellation)
    {
        logger.LogInformation("Email to {To}: {Subject}\n{Body}", message.To, message.Subject, message.Body);
        return Task.FromResult(new EmailReply(true, $"msg-{message.IdempotencyKey:N}"));
    }
}
