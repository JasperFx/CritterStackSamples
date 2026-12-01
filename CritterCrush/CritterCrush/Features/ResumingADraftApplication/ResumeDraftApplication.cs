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
/// the command of ResumeDraftApplication.
/// </summary>
public record ResumeDraftApplication(DraftApplicationId Id);

/// <summary>
/// emitted by ResumeDraftApplication.
/// </summary>
public record DraftApplicationResumed(string Status);

/// <summary>
/// emitted by ResumeDraftApplication.
/// </summary>
public record DraftApplicationClosedDogNoLongerAvailable(string Status);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ResumeDraftApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class ResumeDraftApplicationEndpoint
{
    public static ProblemDetails Validate(ResumeDraftApplication command, DraftApplication draftApplication)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/resume-draft-application")]
    [EmptyResponse]
    public static EventsToAppend Post(ResumeDraftApplication command, [WriteModel] DraftApplication draftApplication)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new EventsToAppend { new DraftApplicationResumed(...), new DraftApplicationClosedDogNoLongerAvailable(...) };
        throw new NotImplementedException("TODO: ResumeDraftApplication");
    }
}
