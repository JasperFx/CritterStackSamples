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
/// the command of SubmitHomeCheckReport.
/// </summary>
public record SubmitHomeCheckReport(HomeCheckId Id, string Outcome, string Notes);

/// <summary>
/// emitted by SubmitHomeCheckReport.
/// </summary>
public record HomeCheckReportSubmitted;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'SubmitHomeCheckReport'.
// It is yours now: the scaffold never writes to this class again.
public static class SubmitHomeCheckReportEndpoint
{
    public static ProblemDetails Validate(SubmitHomeCheckReport command, HomeCheck homeCheck)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/submit-home-check-report")]
    [EmptyResponse]
    public static HomeCheckReportSubmitted? Post(SubmitHomeCheckReport command, [WriteModel] HomeCheck homeCheck)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new HomeCheckReportSubmitted(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter HomeCheck?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: SubmitHomeCheckReport");
    }
}
