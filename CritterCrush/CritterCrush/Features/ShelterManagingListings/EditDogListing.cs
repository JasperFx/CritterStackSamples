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
/// the command of EditDogListing: the shelter corrects a listing. SignificantChange is the board's; it is what
/// tells open applicants their listing changed, in an automation into Notifications that is not built here.
/// </summary>
public record EditDogListing(DogListingId Id, string Name, string Breed, int AgeInMonths, bool SignificantChange);

/// <summary>
/// emitted by EditDogListing.
/// </summary>
public record DogListingEdited(string Name, string Breed, int AgeInMonths, bool SignificantChange);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing listing is Wolverine's own 404, before Validate runs.
/// </summary>
public static class EditDogListingEndpoint
{
    public static ProblemDetails Validate(DogListing dogListing)
        => dogListing.IsRemoved
            ? new ProblemDetails { Detail = "This dog listing has been removed", Status = 400 }
            : WolverineContinue.NoProblems;

    [WolverinePost("/api/edit-dog-listing")]
    [EmptyResponse]
    public static DogListingEdited Post(EditDogListing command, [WriteModel] DogListing dogListing)
        => new(command.Name, command.Breed, command.AgeInMonths, command.SignificantChange);
}
