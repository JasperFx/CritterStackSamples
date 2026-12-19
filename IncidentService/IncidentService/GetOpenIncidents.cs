using Marten;
using Wolverine.Http;

namespace IncidentService;

#region sample_get_open_incidents

public static class GetOpenIncidentsEndpoint
{
    // Reads the asynchronous IncidentSummary view, so a new incident shows up here
    // a moment after it is logged, not in the same transaction
    [WolverineGet("/api/incidents/open")]
    public static Task<IReadOnlyList<IncidentSummary>> Get(IQuerySession session, CancellationToken token)
        => session.Query<IncidentSummary>()
            .Where(x => x.Status != IncidentStatus.Closed)
            .OrderBy(x => x.Description)
            .ToListAsync(token);
}

#endregion
