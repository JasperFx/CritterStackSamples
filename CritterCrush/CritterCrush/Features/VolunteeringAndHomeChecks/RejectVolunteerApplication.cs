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

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the command of RejectVolunteerApplication.
/// </summary>
public record RejectVolunteerApplication(VolunteerApplicationId Id, string Reason);

/// <summary>
/// emitted by RejectVolunteerApplication.
/// </summary>
public record VolunteerApplicationRejected;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RejectVolunteerApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class RejectVolunteerApplicationEndpoint
{
    public static ProblemDetails Validate(RejectVolunteerApplication command, VolunteerApplication volunteerApplication)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/reject-volunteer-application")]
    [EmptyResponse]
    public static VolunteerApplicationRejected? Post(
        RejectVolunteerApplication command,
        [WriteModel] VolunteerApplication volunteerApplication)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new VolunteerApplicationRejected(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter VolunteerApplication?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: RejectVolunteerApplication");
    }
}
