// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.FosteringADog;

/// <summary>
/// the command of MarkFosterDogReadyForAdoption.
/// </summary>
public record MarkFosterDogReadyForAdoption(FosterApplicationId Id);

/// <summary>
/// emitted by MarkFosterDogReadyForAdoption.
/// </summary>
public record FosterDogMarkedReadyForAdoption;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'MarkFosterDogReadyForAdoption'.
// It is yours now: the scaffold never writes to this class again.
public static class MarkFosterDogReadyForAdoptionEndpoint
{
    public static ProblemDetails Validate(MarkFosterDogReadyForAdoption command, FosterApplication fosterApplication)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/mark-foster-dog-ready-for-adoption")]
    [EmptyResponse]
    public static FosterDogMarkedReadyForAdoption? Post(
        MarkFosterDogReadyForAdoption command,
        [WriteModel] FosterApplication fosterApplication)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new FosterDogMarkedReadyForAdoption(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter FosterApplication?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: MarkFosterDogReadyForAdoption");
    }
}
