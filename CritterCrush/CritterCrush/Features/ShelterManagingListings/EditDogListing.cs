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
/// the command of EditDogListing.
/// </summary>
public record EditDogListing(bool SignificantChange);

/// <summary>
/// emitted by EditDogListing.
/// </summary>
public record DogListingEdited(bool SignificantChange);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'EditDogListing'.
// It is yours now: the scaffold never writes to this class again.
public static class EditDogListingEndpoint
{
    public static ProblemDetails Validate(EditDogListing command, DogListing dogListing)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/edit-dog-listing")]
    [EmptyResponse]
    public static DogListingEdited? Post(EditDogListing command, [WriteModel] DogListing dogListing)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new DogListingEdited(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter DogListing?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: EditDogListing");
    }
}
