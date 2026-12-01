// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.TheShelterRescueOrgSigningUp;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterManagingListings;

/// <summary>
/// the command of UpdateListingStatus.
/// </summary>
public record UpdateListingStatus(DogListingId Id, string Status);

/// <summary>
/// emitted by UpdateListingStatus.
/// </summary>
public record ListingStatusUpdated;

/// <summary>
/// emitted by UpdateListingStatus.
/// </summary>
public record ListingStatusUpdateBlockedAdoptedRequiresApproval;

/// <summary>
/// emitted by UpdateListingStatus.
/// </summary>
public record ApplicationsCancelledForRemovedListing;

/// <summary>
/// emitted by UpdateListingStatus.
/// </summary>
public record ApplicantNotifiedOfListingChange;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'UpdateListingStatus'.
// It is yours now: the scaffold never writes to this class again.
public static class UpdateListingStatusEndpoint
{
    public static ProblemDetails Validate(UpdateListingStatus command, DogListing dogListing)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/update-listing-status")]
    [EmptyResponse]
    public static EventsToAppend Post(UpdateListingStatus command, [WriteModel] DogListing dogListing)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new EventsToAppend { new ListingStatusUpdated(...), new ListingStatusUpdateBlockedAdoptedRequiresApproval(...) };
        throw new NotImplementedException("TODO: UpdateListingStatus");
    }
}
