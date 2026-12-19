namespace IncidentService.Tests;

#region sample_recording_email_gateway

/// <summary>
/// Stands in for the email provider in every test host: it records what the service asked it to
/// send, and can be told to refuse.
/// </summary>
public class RecordingEmailGateway : IEmailGateway
{
    private readonly List<(Guid CustomerId, string Text)> _sent = [];

    public bool Refuse { get; set; }

    public IReadOnlyList<(Guid CustomerId, string Text)> Sent
    {
        get { lock (_sent) return _sent.ToArray(); }
    }

    public Task<bool> SendAsync(Guid customerId, string text, CancellationToken token)
    {
        if (Refuse) return Task.FromResult(false);

        lock (_sent) _sent.Add((customerId, text));
        return Task.FromResult(true);
    }

    public void Reset()
    {
        Refuse = false;
        lock (_sent) _sent.Clear();
    }
}

#endregion
