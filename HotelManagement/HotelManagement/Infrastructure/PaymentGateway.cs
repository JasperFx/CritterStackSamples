namespace HotelManagement.Infrastructure;

// The payment gateway: a request/reply service outside the hotel. Card details never reach the hotel, only the
// token the guest's browser got from the gateway. Every call that moves money carries an idempotency key
// (the booking's id, #56 item 5), so a retried message never captures or charges twice
public interface IPaymentGateway
{
    Task<HoldReply> AuthorizeHold(string cardToken, decimal amount, CancellationToken cancellation);
    Task<PaymentReply> VoidHold(string authorizationId, CancellationToken cancellation);
    Task<PaymentReply> CaptureHold(string authorizationId, decimal amount, Guid idempotencyKey, CancellationToken cancellation);
    Task<PaymentReply> ChargeCard(string cardToken, decimal amount, Guid idempotencyKey, CancellationToken cancellation);
}

public record HoldReply(bool Approved, string? AuthorizationId, string? DeclineReason = null);

public record PaymentReply(bool Approved, string? DeclineReason = null);

// The sandbox the running app talks to: it approves everything
public class SandboxPaymentGateway(ILogger<SandboxPaymentGateway> logger) : IPaymentGateway
{
    public Task<HoldReply> AuthorizeHold(string cardToken, decimal amount, CancellationToken cancellation)
    {
        var authorizationId = $"auth-{Guid.CreateVersion7():N}";
        logger.LogInformation("Sandbox: hold of {Amount} on {CardToken} approved as {AuthorizationId}", amount, cardToken, authorizationId);
        return Task.FromResult(new HoldReply(true, authorizationId));
    }

    public Task<PaymentReply> VoidHold(string authorizationId, CancellationToken cancellation)
    {
        logger.LogInformation("Sandbox: hold {AuthorizationId} voided", authorizationId);
        return Task.FromResult(new PaymentReply(true));
    }

    public Task<PaymentReply> CaptureHold(string authorizationId, decimal amount, Guid idempotencyKey, CancellationToken cancellation)
    {
        logger.LogInformation("Sandbox: captured {Amount} of hold {AuthorizationId} (key {Key})", amount, authorizationId, idempotencyKey);
        return Task.FromResult(new PaymentReply(true));
    }

    public Task<PaymentReply> ChargeCard(string cardToken, decimal amount, Guid idempotencyKey, CancellationToken cancellation)
    {
        logger.LogInformation("Sandbox: charged {Amount} to {CardToken} (key {Key})", amount, cardToken, idempotencyKey);
        return Task.FromResult(new PaymentReply(true));
    }
}
