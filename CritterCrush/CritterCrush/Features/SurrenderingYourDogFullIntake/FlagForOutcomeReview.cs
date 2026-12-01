// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.SurrenderingYourDog;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// the command of FlagForOutcomeReview.
/// </summary>
public record FlagForOutcomeReview(SurrenderId Id, Guid DogId, string Reason, string FlaggedBy);

/// <summary>
/// emitted by FlagForOutcomeReview.
/// </summary>
public record OutcomeReviewFlagged;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'FlagForOutcomeReview'.
// It is yours now: the scaffold never writes to this class again.
public static class FlagForOutcomeReviewEndpoint
{
    public static ProblemDetails Validate(FlagForOutcomeReview command, Surrender surrender)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/flag-for-outcome-review")]
    [EmptyResponse]
    public static OutcomeReviewFlagged? Post(FlagForOutcomeReview command, [WriteModel] Surrender surrender)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new OutcomeReviewFlagged(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Surrender?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: FlagForOutcomeReview");
    }
}
