// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of AddDogListing: the shelter lists a dog. The board's "Add First Dog Listing" and
/// ShelterManagingListings' "Add Dog Listing" are this one command. Name, Breed and AgeInMonths are the
/// Shelter Dog Listings view's columns; the board gives the command no props.
/// </summary>
public record AddDogListing(ShelterId ShelterId, string Name, string Breed, int AgeInMonths);

/// <summary>
/// emitted by AddDogListing: the listing exists, NotReadyYet, as every new listing starts.
/// </summary>
public record DogListingAdded(ShelterId ShelterId, string Name, string Breed, int AgeInMonths, DogListingStatus Status);

/// <summary>
/// The listing is its own stream, minted here, and the response says where to read it. The shelter's stream is
/// only read: an account that is not active yet cannot list dogs, and one that does not exist is a 404.
/// </summary>
public static class AddDogListingEndpoint
{
    public static ProblemDetails Validate(Shelter shelter)
        => shelter.IsActive
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "This shelter account is not active", Status = 400 };

    [WolverinePost("/api/add-dog-listing")]
    public static (CreationResponse<DogListingId>, StartStream) Post(AddDogListing command, [ReadModel] Shelter shelter)
    {
        var id = new DogListingId(Guid.CreateVersion7());
        return (
            new CreationResponse<DogListingId>($"/api/dog-listings/{id.Value}", id),
            Storage.StartStream<DogListing>(id.Value,
                new DogListingAdded(command.ShelterId, command.Name, command.Breed, command.AgeInMonths, DogListingStatus.NotReadyYet)));
    }
}
