// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using JasperFx.Events;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the read model of VolunteerApplicationsQueue: one row per application, folded from that application's own
/// stream, so it is a single-stream snapshot keyed by the stream's identity (Snapshot&lt;T&gt; in Program.cs).
/// </summary>
public class VolunteerApplicationsQueue
{
    public VolunteerApplicationId Id { get; set; }
    public VolunteerApplicationId VolunteerApplicationId { get; set; }
    public Guid ApplicantOwnerId { get; set; }
    public string AreasOfInterest { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public static VolunteerApplicationsQueue Create(IEvent<VolunteerApplicationSubmitted> e) => new()
    {
        Id = new VolunteerApplicationId(e.StreamId),
        VolunteerApplicationId = new VolunteerApplicationId(e.StreamId),
        ApplicantOwnerId = e.Data.ApplicantOwnerId,
        AreasOfInterest = e.Data.AreasOfInterest,
        Status = nameof(VolunteerApplicationStatus.Submitted)
    };

    public void Apply(VolunteerApplicationReviewed e) => Status = nameof(VolunteerApplicationStatus.Reviewed);

    public void Apply(VolunteerApproved e) => Status = nameof(VolunteerApplicationStatus.Approved);

    public void Apply(VolunteerApplicationRejected e) => Status = nameof(VolunteerApplicationStatus.Rejected);
}

public static class GetVolunteerApplicationsQueueEndpoint
{
    [WolverineGet("/api/volunteer-applications-queue/{id}")]
    public static VolunteerApplicationsQueue Get([Entity(Required = true)] VolunteerApplicationsQueue row) => row;
}
