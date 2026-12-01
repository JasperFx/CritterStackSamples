// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using System.Threading;
using System.Threading.Tasks;
using CritterCrush.TheShelterRescueOrgSigningUp;
using Marten;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ResumingADraftApplication;

/// <summary>
/// the command of ResumeDraftApplication: the member reopens a draft from their list.
/// </summary>
public record ResumeDraftApplication(DraftApplicationId Id);

/// <summary>
/// emitted by ResumeDraftApplication: the dog is still listed, and the draft stays a Draft.
/// </summary>
public record DraftApplicationResumed(DraftApplicationStatus Status);

/// <summary>
/// emitted by ResumeDraftApplication: the dog's listing is gone, so the draft closes.
/// </summary>
public record DraftApplicationClosedDogNoLongerAvailable(DraftApplicationStatus Status);

/// <summary>Whether the draft's dog is still listed: a listing that exists and was not removed.</summary>
public record DogStillListed(bool IsListed);

/// <summary>
/// The board's note: Resume itself checks the listing and either leaves the draft a Draft or closes it, in the same
/// response. A closed draft is not reopened; a missing draft is Wolverine's own 404.
/// </summary>
public static class ResumeDraftApplicationEndpoint
{
    public static async Task<DogStillListed> LoadAsync(DraftApplication draftApplication, IQuerySession session, CancellationToken token)
    {
        var listing = await session.LoadAsync<DogListing>(draftApplication.DogListingId, token);
        return new DogStillListed(listing is { IsRemoved: false });
    }

    public static ProblemDetails Validate(DraftApplication draftApplication)
        => draftApplication.IsClosed
            ? new ProblemDetails { Detail = "This draft application is closed", Status = 400 }
            : WolverineContinue.NoProblems;

    [WolverinePost("/api/resume-draft-application")]
    [EmptyResponse]
    public static EventsToAppend Post(ResumeDraftApplication command, [WriteModel] DraftApplication draftApplication, DogStillListed dog)
        => dog.IsListed
            ? new EventsToAppend { new DraftApplicationResumed(DraftApplicationStatus.Draft) }
            : new EventsToAppend { new DraftApplicationClosedDogNoLongerAvailable(DraftApplicationStatus.ClosedDogNoLongerAvailable) };
}
