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
/// the command of EndFosterPlacement.
/// </summary>
public record EndFosterPlacement(FosterApplicationId Id, string Reason);

/// <summary>
/// emitted by EndFosterPlacement.
/// </summary>
public record FosterPlacementEnded;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'EndFosterPlacement'.
// It is yours now: the scaffold never writes to this class again.
public static class EndFosterPlacementEndpoint
{
    public static ProblemDetails Validate(EndFosterPlacement command, FosterApplication fosterApplication)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/end-foster-placement")]
    [EmptyResponse]
    public static FosterPlacementEnded? Post(
        EndFosterPlacement command,
        [WriteModel] FosterApplication fosterApplication)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new FosterPlacementEnded(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter FosterApplication?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: EndFosterPlacement");
    }
}
