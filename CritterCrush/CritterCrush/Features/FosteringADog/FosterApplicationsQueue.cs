// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using JasperFx.Events;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.FosteringADog;

/// <summary>
/// the read model of FosterApplicationsQueue: one row per application, folded from that application's own stream,
/// so it is a single-stream snapshot keyed by the stream's identity (Snapshot&lt;T&gt; in Program.cs).
/// </summary>
public class FosterApplicationsQueue
{
    public FosterApplicationId Id { get; set; }
    public FosterApplicationId FosterApplicationId { get; set; }
    public Guid ApplicantOwnerId { get; set; }
    public string Status { get; set; } = string.Empty;

    public static FosterApplicationsQueue Create(IEvent<FosterApplicationSubmitted> e) => new()
    {
        Id = new FosterApplicationId(e.StreamId),
        FosterApplicationId = new FosterApplicationId(e.StreamId),
        ApplicantOwnerId = e.Data.ApplicantOwnerId,
        Status = nameof(FosterApplicationStatus.Submitted)
    };

    public void Apply(FosterApplicationReviewed e) => Status = nameof(FosterApplicationStatus.Reviewed);

    public void Apply(FosterCaregiverApproved e) => Status = nameof(FosterApplicationStatus.Approved);

    public void Apply(FosterApplicationRejected e) => Status = nameof(FosterApplicationStatus.Rejected);
}

public static class GetFosterApplicationsQueueEndpoint
{
    [WolverineGet("/api/foster-applications-queue/{id}")]
    public static FosterApplicationsQueue Get([Entity(Required = true)] FosterApplicationsQueue row) => row;
}
