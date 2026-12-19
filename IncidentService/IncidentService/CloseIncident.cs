using JasperFx.Core;
using Wolverine;
using Wolverine.Http;
using Wolverine.Http.Marten;
using Wolverine.Marten;

namespace IncidentService;

public record CloseIncident(
    Guid ClosedBy,
    int Version
);

#region sample_close_incident

public static class CloseIncidentEndpoint
{
    [WolverinePost("/api/incidents/{incidentId:guid}/close")]
    public static (UpdatedAggregate, Events, OutgoingMessages) Post(
        CloseIncident command,
        [Aggregate("incidentId")] Incident incident)
    {
        // Closing a closed incident is not an error, it just doesn't do anything
        if (incident.Status == IncidentStatus.Closed)
        {
            return (new UpdatedAggregate(), [], []);
        }

        return (
            // Return the latest view of the Incident as the response body
            new UpdatedAggregate(),

            // A new event to be appended to the Incident stream
            [new IncidentClosed(command.ClosedBy)],

            // Two messages, both through Wolverine's outbox, so neither goes anywhere unless
            // the event is committed: tell the customer now, and archive the incident in three days
            [
                new NotifyCustomer(incident.Id, incident.CustomerId, "Your incident has been closed"),
                new ArchiveIncident(incident.Id).DelayedFor(3.Days())
            ]);
    }
}

#endregion
