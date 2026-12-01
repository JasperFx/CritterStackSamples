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

namespace CritterCrush.ResumingADraftApplication;

/// <summary>
/// the command of EditApplicationDetails.
/// </summary>
public record EditApplicationDetails(DraftApplicationId Id);

/// <summary>
/// emitted by EditApplicationDetails.
/// </summary>
public record ApplicationDetailsEdited;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'EditApplicationDetails'.
// It is yours now: the scaffold never writes to this class again.
public static class EditApplicationDetailsEndpoint
{
    public static ProblemDetails Validate(EditApplicationDetails command, DraftApplication draftApplication)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/edit-application-details")]
    [EmptyResponse]
    public static ApplicationDetailsEdited? Post(
        EditApplicationDetails command,
        [WriteModel] DraftApplication draftApplication)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new ApplicationDetailsEdited(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter DraftApplication?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: EditApplicationDetails");
    }
}
