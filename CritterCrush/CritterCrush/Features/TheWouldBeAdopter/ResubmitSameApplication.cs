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

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// the command of ResubmitSameApplication.
/// </summary>
public record ResubmitSameApplication(ApplicationId Id);

/// <summary>
/// emitted by ResubmitSameApplication.
/// </summary>
public record DuplicateSubmissionIgnored(bool WasDuplicate);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ResubmitSameApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class ResubmitSameApplicationEndpoint
{
    public static ProblemDetails Validate(ResubmitSameApplication command, Application application)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/resubmit-same-application")]
    [EmptyResponse]
    public static DuplicateSubmissionIgnored? Post(
        ResubmitSameApplication command,
        [WriteModel] Application application)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new DuplicateSubmissionIgnored(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Application?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: ResubmitSameApplication");
    }
}
