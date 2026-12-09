namespace HotelManagement.Infrastructure;

/// <summary>
/// The payment gateway, a request/reply service outside the hotel. The guest's browser tokenizes the card with the
/// gateway directly, so the hotel only ever holds a card token.
/// </summary>
public interface IPaymentGateway
{
    /// <summary>Reserve <paramref name="amount"/> on the card without collecting it.</summary>
    Task<HoldReply> AuthorizeHoldAsync(string cardToken, decimal amount, CancellationToken cancellation);

    /// <summary>Release a hold that will never be captured.</summary>
    Task<GatewayReply> VoidHoldAsync(string authorizationId, CancellationToken cancellation);

    /// <summary>Collect <paramref name="amount"/> of a hold. Anything held beyond it is released.</summary>
    Task<GatewayReply> CaptureHoldAsync(string authorizationId, decimal amount, CancellationToken cancellation);

    /// <summary>Charge the card for <paramref name="amount"/>, outside any hold.</summary>
    Task<GatewayReply> ChargeCardAsync(string cardToken, decimal amount, CancellationToken cancellation);
}

public record HoldReply(bool Approved, string? AuthorizationId = null, string? DeclineReason = null);

public record GatewayReply(bool Approved, string? DeclineReason = null);

/// <summary>
/// The gateway's sandbox, for running the sample: it approves everything. A real application registers its payment
/// provider's client instead.
/// </summary>
public class SandboxPaymentGateway : IPaymentGateway
{
    public Task<HoldReply> AuthorizeHoldAsync(string cardToken, decimal amount, CancellationToken cancellation)
        => Task.FromResult(new HoldReply(true, $"auth-{Guid.NewGuid():N}"));

    public Task<GatewayReply> VoidHoldAsync(string authorizationId, CancellationToken cancellation)
        => Task.FromResult(new GatewayReply(true));

    public Task<GatewayReply> CaptureHoldAsync(string authorizationId, decimal amount, CancellationToken cancellation)
        => Task.FromResult(new GatewayReply(true));

    public Task<GatewayReply> ChargeCardAsync(string cardToken, decimal amount, CancellationToken cancellation)
        => Task.FromResult(new GatewayReply(true));
}
