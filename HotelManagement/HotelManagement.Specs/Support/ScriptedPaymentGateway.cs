using HotelManagement.Infrastructure;

namespace HotelManagement.Specs.Support;

/// <summary>
/// The payment gateway as a specification states it: each reply is given up front, and every request is recorded so
/// a specification can say what the hotel asked for, or that it never asked. A call nobody scripted is approved.
/// </summary>
public class ScriptedPaymentGateway : IPaymentGateway
{
    private readonly Lock _lock = new();

    public HoldReply? HoldReply { get; set; }
    public GatewayReply? CaptureReply { get; set; }
    public GatewayReply? ChargeReply { get; set; }

    public List<GatewayRequest> Requests { get; } = [];

    public void Reset()
    {
        lock (_lock)
        {
            HoldReply = null;
            CaptureReply = null;
            ChargeReply = null;
            Requests.Clear();
        }
    }

    public IReadOnlyList<GatewayRequest> RequestsFor(string call)
    {
        lock (_lock) return Requests.Where(x => x.Call == call).ToList();
    }

    private void record(string call, string reference, decimal amount)
    {
        lock (_lock) Requests.Add(new GatewayRequest(call, reference, amount));
    }

    public Task<HoldReply> AuthorizeHoldAsync(string cardToken, decimal amount, CancellationToken cancellation)
    {
        record(GatewayRequest.AuthorizeHold, cardToken, amount);
        return Task.FromResult(HoldReply ?? new HoldReply(true, $"auth-{Guid.NewGuid():N}"));
    }

    public Task<GatewayReply> VoidHoldAsync(string authorizationId, CancellationToken cancellation)
    {
        record(GatewayRequest.VoidHold, authorizationId, 0m);
        return Task.FromResult(new GatewayReply(true));
    }

    public Task<GatewayReply> CaptureHoldAsync(string authorizationId, decimal amount, CancellationToken cancellation)
    {
        record(GatewayRequest.CaptureHold, authorizationId, amount);
        return Task.FromResult(CaptureReply ?? new GatewayReply(true));
    }

    public Task<GatewayReply> ChargeCardAsync(string cardToken, decimal amount, CancellationToken cancellation)
    {
        record(GatewayRequest.ChargeCard, cardToken, amount);
        return Task.FromResult(ChargeReply ?? new GatewayReply(true));
    }
}

/// <summary>One request the hotel made of the payment gateway: a card token or authorization id, and an amount.</summary>
public record GatewayRequest(string Call, string Reference, decimal Amount)
{
    public const string AuthorizeHold = "Authorize Hold";
    public const string VoidHold = "Void Hold";
    public const string CaptureHold = "Capture Hold";
    public const string ChargeCard = "Charge Card";
}
