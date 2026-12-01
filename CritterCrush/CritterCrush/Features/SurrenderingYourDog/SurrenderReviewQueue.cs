// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using JasperFx.Events;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.SurrenderingYourDog;

/// <summary>
/// the read model of SurrenderReviewQueue: one row per surrender request, folded from that request's own stream,
/// so it is a single-stream snapshot keyed by the stream's identity (Snapshot&lt;T&gt; in Program.cs).
/// OwnerOwnerId is the board's name for the member surrendering the dog.
/// </summary>
public class SurrenderReviewQueue
{
    public SurrenderId Id { get; set; }
    public SurrenderId SurrenderId { get; set; }
    public string DogName { get; set; } = string.Empty;
    public Guid OwnerOwnerId { get; set; }
    public string Status { get; set; } = string.Empty;

    public static SurrenderReviewQueue Create(IEvent<DogSurrenderRequested> e) => new()
    {
        Id = new SurrenderId(e.StreamId),
        SurrenderId = new SurrenderId(e.StreamId),
        DogName = e.Data.DogName,
        OwnerOwnerId = e.Data.OwnerId,
        Status = nameof(SurrenderStatus.Requested)
    };

    public void Apply(SurrenderRequestReviewed e) => Status = nameof(SurrenderStatus.Reviewed);

    public void Apply(AdditionalSurrenderDetailsRequested e) => Status = nameof(SurrenderStatus.AdditionalDetailsRequested);

    public void Apply(AdditionalSurrenderDetailsSubmitted e) => Status = nameof(SurrenderStatus.AdditionalDetailsSubmitted);

    public void Apply(DogSurrenderAccepted e) => Status = nameof(SurrenderStatus.Accepted);

    public void Apply(DogSurrenderDeclined e) => Status = nameof(SurrenderStatus.Declined);
}

public static class GetSurrenderReviewQueueEndpoint
{
    [WolverineGet("/api/surrender-review-queue/{id}")]
    public static SurrenderReviewQueue Get([Entity(Required = true)] SurrenderReviewQueue row) => row;
}
