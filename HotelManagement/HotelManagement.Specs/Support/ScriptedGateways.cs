using HotelManagement.Infrastructure;

namespace HotelManagement.Specs.Support;

// The gateways as each specification scripts them: a reply queued per call, and every call recorded. A call nobody
// scripted is declined (or not accepted) rather than thrown: the automations a specification's act sets off downstream
// (a checkout settles the folio) reach the gateways too. "A test with no response never reaches the gateway" is
// asserted from the recorded calls instead
public class ScriptedPaymentGateway : IPaymentGateway
{
    public Queue<HoldReply> HoldReplies { get; } = new();
    public Queue<PaymentReply> CaptureReplies { get; } = new();
    public Queue<PaymentReply> ChargeReplies { get; } = new();
    public List<string> Calls { get; } = new();

    public void Reset()
    {
        HoldReplies.Clear(); CaptureReplies.Clear(); ChargeReplies.Clear();
        lock (Calls) Calls.Clear();
    }

    private void Record(string call) { lock (Calls) Calls.Add(call); }

    public Task<HoldReply> AuthorizeHold(string cardToken, decimal amount, CancellationToken cancellation)
    {
        Record($"AuthorizeHold {cardToken} {amount:0.00}");
        return HoldReplies.TryDequeue(out var reply)
            ? Task.FromResult(reply)
            : Task.FromResult(new HoldReply(false, null, "not scripted"));
    }

    public Task<PaymentReply> VoidHold(string authorizationId, CancellationToken cancellation)
    {
        Record($"VoidHold {authorizationId}");
        return Task.FromResult(new PaymentReply(true));
    }

    public Task<PaymentReply> CaptureHold(string authorizationId, decimal amount, Guid idempotencyKey, CancellationToken cancellation)
    {
        Record($"CaptureHold {authorizationId} {amount:0.00} key {idempotencyKey}");
        return CaptureReplies.TryDequeue(out var reply)
            ? Task.FromResult(reply)
            : Task.FromResult(new PaymentReply(false, "not scripted"));
    }

    public Task<PaymentReply> ChargeCard(string cardToken, decimal amount, Guid idempotencyKey, CancellationToken cancellation)
    {
        Record($"ChargeCard {cardToken} {amount:0.00} key {idempotencyKey}");
        return ChargeReplies.TryDequeue(out var reply)
            ? Task.FromResult(reply)
            : Task.FromResult(new PaymentReply(false, "not scripted"));
    }

    public string[] CallsMade() { lock (Calls) return Calls.ToArray(); }
}

public class ScriptedEmailGateway : IEmailGateway
{
    public Queue<EmailReply> Replies { get; } = new();
    public List<EmailMessage> Sent { get; } = new();

    public void Reset()
    {
        Replies.Clear();
        lock (Sent) Sent.Clear();
    }

    public Task<EmailReply> SendEmail(EmailMessage message, CancellationToken cancellation)
    {
        lock (Sent) Sent.Add(message);
        return Replies.TryDequeue(out var reply)
            ? Task.FromResult(reply)
            : Task.FromResult(new EmailReply(false, null));
    }

    public EmailMessage[] SentEmails() { lock (Sent) return Sent.ToArray(); }
}
