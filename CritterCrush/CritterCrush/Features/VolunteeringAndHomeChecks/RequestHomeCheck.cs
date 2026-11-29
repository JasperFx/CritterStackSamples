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

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the command of RequestHomeCheck.
/// </summary>
public record RequestHomeCheck(Guid ApplicationId);

/// <summary>
/// emitted by RequestHomeCheck.
/// </summary>
public record HomeCheckRequested;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RequestHomeCheck'.
// It is yours now: the scaffold never writes to this class again.
public static class RequestHomeCheckEndpoint
{
    public static ProblemDetails Validate(RequestHomeCheck command)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/request-home-check")]
    public static (CreationResponse<HomeCheckId>, StartStream) Post(RequestHomeCheck command)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new HomeCheckId(Guid.CreateVersion7());
        //     return (new CreationResponse<HomeCheckId>($"/api/home-check/{id.Value}", id), Storage.StartStream<HomeCheck>(id.Value, new HomeCheckRequested(...)));
        throw new NotImplementedException("TODO: RequestHomeCheck");
    }
}
