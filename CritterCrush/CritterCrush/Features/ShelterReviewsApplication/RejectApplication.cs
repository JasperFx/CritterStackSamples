// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.TheWouldBeAdopter;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of RejectApplication.
/// </summary>
public record RejectApplication(ApplicationId Id, string Reason);

/// <summary>
/// emitted by RejectApplication.
/// </summary>
public record ApplicationRejected(string RejectionReason);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RejectApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class RejectApplicationEndpoint
{
    public static ProblemDetails Validate(RejectApplication command, Application application)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/reject-application")]
    [EmptyResponse]
    public static ApplicationRejected? Post(RejectApplication command, [WriteModel] Application application)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new ApplicationRejected(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Application?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: RejectApplication");
    }
}
