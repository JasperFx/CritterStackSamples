using HotelManagement.Infrastructure;

namespace HotelManagement.Specs.Support;

/// <summary>The email gateway as a specification states it. An email nobody scripted is accepted.</summary>
public class ScriptedEmailGateway : IEmailGateway
{
    private readonly Lock _lock = new();

    public EmailReply? Reply { get; set; }

    public List<OutgoingEmail> Sent { get; } = [];

    public void Reset()
    {
        lock (_lock)
        {
            Reply = null;
            Sent.Clear();
        }
    }

    public IReadOnlyList<OutgoingEmail> SentEmails()
    {
        lock (_lock) return Sent.ToList();
    }

    public Task<EmailReply> SendAsync(OutgoingEmail email, CancellationToken cancellation)
    {
        lock (_lock) Sent.Add(email);
        return Task.FromResult(Reply ?? new EmailReply(true, $"msg-{Guid.NewGuid():N}"));
    }
}
