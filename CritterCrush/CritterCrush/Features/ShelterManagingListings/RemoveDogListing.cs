// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheShelterRescueOrgSigningUp;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterManagingListings;

/// <summary>
/// the command of RemoveDogListing: the shelter takes a listing down.
/// </summary>
public record RemoveDogListing(DogListingId Id);

/// <summary>
/// emitted by RemoveDogListing. The board cancels the listing's open applications from it, in an automation
/// into Notifications and TheWouldBeAdopter that is not built here.
/// </summary>
public record DogListingRemoved;

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing listing is Wolverine's own 404, before Validate runs.
/// </summary>
public static class RemoveDogListingEndpoint
{
    public static ProblemDetails Validate(DogListing dogListing)
        => dogListing.IsRemoved
            ? new ProblemDetails { Detail = "This dog listing has been removed", Status = 400 }
            : WolverineContinue.NoProblems;

    [WolverinePost("/api/remove-dog-listing")]
    [EmptyResponse]
    public static DogListingRemoved Post(RemoveDogListing command, [WriteModel] DogListing dogListing) => new();
}
