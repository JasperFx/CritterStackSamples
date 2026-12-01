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

namespace CritterCrush.ResumingADraftApplication;

/// <summary>
/// the command of StartDraftApplication.
/// </summary>
public record StartDraftApplication;

/// <summary>
/// emitted by StartDraftApplication.
/// </summary>
public record DraftApplicationStarted(bool WasExisting);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'StartDraftApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class StartDraftApplicationEndpoint
{
    public static ProblemDetails Validate(StartDraftApplication command)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/start-draft-application")]
    public static (CreationResponse<DraftApplicationId>, StartStream) Post(StartDraftApplication command)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new DraftApplicationId(Guid.CreateVersion7());
        //     return (new CreationResponse<DraftApplicationId>($"/api/draft-application/{id.Value}", id), Storage.StartStream<DraftApplication>(id.Value, new DraftApplicationStarted(...)));
        throw new NotImplementedException("TODO: StartDraftApplication");
    }
}
