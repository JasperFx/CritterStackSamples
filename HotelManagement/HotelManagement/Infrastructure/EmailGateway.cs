namespace HotelManagement.Infrastructure;

/// <summary>The email gateway, a request/reply service outside the hotel.</summary>
public interface IEmailGateway
{
    /// <summary>
    /// Send one email. A second send with the same <see cref="OutgoingEmail.IdempotencyKey"/> is not delivered again.
    /// </summary>
    Task<EmailReply> SendAsync(OutgoingEmail email, CancellationToken cancellation);
}

public record OutgoingEmail(string To, string Subject, string Body, Guid IdempotencyKey);

public record EmailReply(bool Accepted, string? MessageId = null);

/// <summary>Writes the email to the log instead of sending it, for running the sample.</summary>
public class LoggingEmailGateway(ILogger<LoggingEmailGateway> logger) : IEmailGateway
{
    public Task<EmailReply> SendAsync(OutgoingEmail email, CancellationToken cancellation)
    {
        logger.LogInformation("Email to {To}: {Subject}\n{Body}", email.To, email.Subject, email.Body);
        return Task.FromResult(new EmailReply(true, $"msg-{email.IdempotencyKey:N}"));
    }
}
