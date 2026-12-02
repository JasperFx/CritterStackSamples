// Imported from an event model by `critterstack import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.VolunteerShiftRoster;

/// <summary>
/// the command of SignUpForShift.
/// </summary>
public record SignUpForShift(ShiftId Id);

/// <summary>
/// emitted by SignUpForShift.
/// consumed by ShiftRoster.
/// </summary>
public record VolunteerSignedUpForShift;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'SignUpForShift'.
// It is yours now: the scaffold never writes to this class again.
public static class SignUpForShiftEndpoint
{
    public static ProblemDetails Validate(SignUpForShift command, Shift shift)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/sign-up-for-shift")]
    [EmptyResponse]
    public static VolunteerSignedUpForShift? Post(SignUpForShift command, [WriteModel] Shift shift)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new VolunteerSignedUpForShift(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Shift?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: SignUpForShift");
    }
}
