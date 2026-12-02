// Imported from an event model by `critterstack import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using CritterCrush;
using Microsoft.AspNetCore.Mvc;
using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.VolunteerShiftRoster;

/// <summary>
/// the command of CreateShift.
/// </summary>
public record CreateShift;

/// <summary>
/// emitted by CreateShift.
/// consumed by OpenShifts.
/// </summary>
public record ShiftCreated;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'CreateShift'.
// It is yours now: the scaffold never writes to this class again.
public static class CreateShiftEndpoint
{
    public static ProblemDetails Validate(CreateShift command)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/create-shift")]
    public static (CreationResponse<ShiftId>, StartStream) Post(CreateShift command)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new ShiftId(Guid.CreateVersion7());
        //     return (new CreationResponse<ShiftId>($"/api/shift/{id.Value}", id), Storage.StartStream<Shift>(id.Value, new ShiftCreated(...)));
        throw new NotImplementedException("TODO: CreateShift");
    }
}
