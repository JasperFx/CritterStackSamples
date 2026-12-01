// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of AddDogListing.
/// </summary>
public record AddDogListing(ShelterId ShelterId);

/// <summary>
/// emitted by AddDogListing.
/// </summary>
public record DogListingAdded(string Status);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'AddDogListing'.
// It is yours now: the scaffold never writes to this class again.
public static class AddDogListingEndpoint
{
    public static ProblemDetails Validate(AddDogListing command, Shelter shelter)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/add-dog-listing")]
    public static (CreationResponse<DogListingId>, StartStream) Post(
        AddDogListing command,
        [WriteModel] Shelter shelter)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new DogListingId(Guid.CreateVersion7());
        //     return (new CreationResponse<DogListingId>($"/api/dog-listing/{id.Value}", id), Storage.StartStream<DogListing>(id.Value, new DogListingAdded(...)));
        throw new NotImplementedException("TODO: AddDogListing");
    }
}
