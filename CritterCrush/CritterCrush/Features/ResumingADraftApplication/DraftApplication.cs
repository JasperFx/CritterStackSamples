// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.ResumingADraftApplication;

/// <summary>The board's draft statuses: a draft is open until its dog is found to be no longer listed.</summary>
public enum DraftApplicationStatus
{
    Draft,
    ClosedDogNoLongerAvailable
}

/// <summary>
/// the stream started by StartDraftApplication: a member's adoption application before it is submitted, for one dog.
/// Its own stream, keyed by <see cref="DraftApplicationId"/>.
/// the aggregate behind ResumeDraftApplication, EditApplicationDetails.
/// </summary>
public class DraftApplication
{
    public DraftApplicationId Id { get; set; }
    public Guid ApplicantOwnerId { get; set; }
    public DogListingId DogListingId { get; set; }
    public string Details { get; set; } = string.Empty;
    public DraftApplicationStatus Status { get; set; }

    public bool IsClosed => Status == DraftApplicationStatus.ClosedDogNoLongerAvailable;

    public void Apply(DraftApplicationStarted e)
    {
        ApplicantOwnerId = e.ApplicantOwnerId;
        DogListingId = e.DogListingId;
        Status = DraftApplicationStatus.Draft;
    }

    public void Apply(ApplicationDetailsEdited e) => Details = e.Details;

    public void Apply(DraftApplicationResumed e) => Status = e.Status;

    public void Apply(DraftApplicationClosedDogNoLongerAvailable e) => Status = e.Status;
}

public static class GetDraftApplicationEndpoint
{
    [WolverineGet("/api/draft-application/{id}")]
    public static DraftApplication Get([Entity(Required = true)] DraftApplication draftApplication) => draftApplication;
}
