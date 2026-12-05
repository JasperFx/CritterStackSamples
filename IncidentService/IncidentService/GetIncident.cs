using Wolverine.Http;
using Wolverine.Marten;

namespace IncidentService;

public static class GetIncidentEndpoint
{
    // [ReadAggregate] uses Marten's FetchLatest(), which reads the Inline snapshot here and
    // would build the Incident from its events with any other projection lifecycle.
    // An unknown id is a 404
    [WolverineGet("/api/incidents/{id:guid}")]
    public static Incident Get([ReadAggregate] Incident incident) => incident;
}
