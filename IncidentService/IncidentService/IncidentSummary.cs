using JasperFx.Events;

namespace IncidentService;

#region sample_incident_summary

/// <summary>
/// The row an agent sees in the list of incidents. Unlike <see cref="Incident" />, nothing decides
/// anything from this view, so it is built asynchronously, by Marten's async daemon, a moment
/// after the events are committed.
/// </summary>
public class IncidentSummary
{
    public Guid Id { get; set; }
    public string Description { get; set; } = "";
    public IncidentStatus Status { get; set; } = IncidentStatus.Pending;
    public IncidentCategory? Category { get; set; }

    public void Apply(IncidentLogged e) => Description = e.Description;
    public void Apply(IncidentCategorised e) => Category = e.Category;
    public void Apply(IncidentResolved _) => Status = IncidentStatus.Resolved;
    public void Apply(IncidentClosed _) => Status = IncidentStatus.Closed;

    public bool ShouldDelete(Archived @event) => true;
}

#endregion
