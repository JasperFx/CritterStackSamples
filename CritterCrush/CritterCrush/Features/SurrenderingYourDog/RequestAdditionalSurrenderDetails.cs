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

namespace CritterCrush.SurrenderingYourDog;

/// <summary>
/// the command of RequestAdditionalSurrenderDetails.
/// </summary>
public record RequestAdditionalSurrenderDetails(SurrenderId Id, string Reason);

/// <summary>
/// emitted by RequestAdditionalSurrenderDetails.
/// </summary>
public record AdditionalSurrenderDetailsRequested;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RequestAdditionalSurrenderDetails'.
// It is yours now: the scaffold never writes to this class again.
public static class RequestAdditionalSurrenderDetailsEndpoint
{
    public static ProblemDetails Validate(RequestAdditionalSurrenderDetails command, Surrender surrender)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/request-additional-surrender-details")]
    [EmptyResponse]
    public static AdditionalSurrenderDetailsRequested? Post(
        RequestAdditionalSurrenderDetails command,
        [WriteModel] Surrender surrender)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new AdditionalSurrenderDetailsRequested(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Surrender?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: RequestAdditionalSurrenderDetails");
    }
}
