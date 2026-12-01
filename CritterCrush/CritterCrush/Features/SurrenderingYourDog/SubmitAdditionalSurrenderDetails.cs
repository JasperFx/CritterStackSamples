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
/// the command of SubmitAdditionalSurrenderDetails.
/// </summary>
public record SubmitAdditionalSurrenderDetails(SurrenderId Id);

/// <summary>
/// emitted by SubmitAdditionalSurrenderDetails.
/// </summary>
public record AdditionalSurrenderDetailsSubmitted;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'SubmitAdditionalSurrenderDetails'.
// It is yours now: the scaffold never writes to this class again.
public static class SubmitAdditionalSurrenderDetailsEndpoint
{
    public static ProblemDetails Validate(SubmitAdditionalSurrenderDetails command, Surrender surrender)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/submit-additional-surrender-details")]
    [EmptyResponse]
    public static AdditionalSurrenderDetailsSubmitted? Post(
        SubmitAdditionalSurrenderDetails command,
        [WriteModel] Surrender surrender)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new AdditionalSurrenderDetailsSubmitted(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Surrender?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: SubmitAdditionalSurrenderDetails");
    }
}
