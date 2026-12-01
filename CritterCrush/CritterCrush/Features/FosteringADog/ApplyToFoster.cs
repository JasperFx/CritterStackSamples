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

namespace CritterCrush.FosteringADog;

/// <summary>
/// the command of ApplyToFoster.
/// </summary>
public record ApplyToFoster(string HomeType, bool HasGarden, bool HasOtherPets, DateTimeOffset AvailableFrom);

/// <summary>
/// emitted by ApplyToFoster.
/// consumed by FosterApplicationsQueue.
/// </summary>
public record FosterApplicationSubmitted;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ApplyToFoster'.
// It is yours now: the scaffold never writes to this class again.
public static class ApplyToFosterEndpoint
{
    public static ProblemDetails Validate(ApplyToFoster command)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/apply-to-foster")]
    public static (CreationResponse<FosterApplicationId>, StartStream) Post(ApplyToFoster command)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new FosterApplicationId(Guid.CreateVersion7());
        //     return (new CreationResponse<FosterApplicationId>($"/api/foster-application/{id.Value}", id), Storage.StartStream<FosterApplication>(id.Value, new FosterApplicationSubmitted(...)));
        throw new NotImplementedException("TODO: ApplyToFoster");
    }
}
