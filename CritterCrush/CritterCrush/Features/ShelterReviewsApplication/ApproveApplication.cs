// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheWouldBeAdopter;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of ApproveApplication.
/// </summary>
public record ApproveApplication(ApplicationId Id);

/// <summary>
/// emitted by ApproveApplication. ShelterManagingListings' ListingAdoption projection reads it, keyed by DogListingId,
/// so UpdateListingStatus knows the listing is adopted. ApplicantOwnerId is for the board's Notifications cascade,
/// which is not built.
/// </summary>
public record ApplicationApproved(DogListingId DogListingId, Guid ApplicantOwnerId);

/// <summary>
/// The board's one hard precondition: the application is under review. A home check (VolunteeringAndHomeChecks) is
/// something the reviewer weighs, not a gate: an application is approved whether or not one was requested.
/// </summary>
public static class ApproveApplicationEndpoint
{
    public static ProblemDetails Validate(Application application)
        => application.Status == ApplicationState.UnderReview
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "Only an application under review can be approved", Status = 400 };

    [WolverinePost("/api/approve-application")]
    [EmptyResponse]
    public static ApplicationApproved Post(ApproveApplication command, [WriteModel] Application application)
        => new(application.DogListingId, application.ApplicantOwnerId);
}
