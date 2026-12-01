// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheShelterRescueOrgSigningUp;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterManagingListings;

/// <summary>
/// the command of UpdateListingStatus: the shelter moves a listing by hand. The board's status values are
/// Available | NotReadyYet | InFoster | PendingAdoption; Adopted is not one a person can set.
/// </summary>
public record UpdateListingStatus(DogListingId Id, DogListingStatus Status);

/// <summary>
/// emitted by UpdateListingStatus.
/// </summary>
public record ListingStatusUpdated(DogListingStatus Status);

/// <summary>
/// emitted by UpdateListingStatus: the change was refused because it reaches Adopted, or leaves it. The board
/// records the refusal as an event on the listing, so the endpoint appends it rather than answering a 400.
/// </summary>
public record ListingStatusUpdateBlockedAdoptedRequiresApproval(DogListingStatus Requested);

/// <summary>
/// emitted by an automation on DogListingRemoved, the board's Cancel Applications For Removed Listing. It cascades
/// into Notifications (one ApplicationCancelledV1 per affected applicant), which is not built, so nothing emits it.
/// </summary>
public record ApplicationsCancelledForRemovedListing;

/// <summary>
/// emitted by an automation on a significant DogListingEdited, the board's Notify Applicant Of Listing Change. It
/// cascades into Notifications (one ApplicationListingChangedV1 per open applicant), which is not built, so nothing
/// emits it.
/// </summary>
public record ApplicantNotifiedOfListingChange;

/// <summary>
/// Adopted is a one-way door: only ShelterReviewsApplication's approval opens it. A request to set it, or to change
/// a listing whose application was approved, is blocked and the block recorded. The approval is read from
/// <see cref="ListingAdoption"/>, keyed by the listing; a removed listing is a 400, a missing one Wolverine's 404.
/// </summary>
public static class UpdateListingStatusEndpoint
{
    public static ProblemDetails Validate(DogListing dogListing)
        => dogListing.IsRemoved
            ? new ProblemDetails { Detail = "This dog listing has been removed", Status = 400 }
            : WolverineContinue.NoProblems;

    [WolverinePost("/api/update-listing-status")]
    [EmptyResponse]
    public static EventsToAppend Post(
        UpdateListingStatus command,
        [WriteModel] DogListing dogListing,
        [Entity(Required = false)] ListingAdoption? adoption)
    {
        var adopted = adoption is not null || dogListing.Status == DogListingStatus.Adopted;

        return command.Status == DogListingStatus.Adopted || adopted
            ? new EventsToAppend { new ListingStatusUpdateBlockedAdoptedRequiresApproval(command.Status) }
            : new EventsToAppend { new ListingStatusUpdated(command.Status) };
    }
}
