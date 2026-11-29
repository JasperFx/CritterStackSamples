// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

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
/// emitted by SubmitHomeCheckReport: the volunteer visited and wrote it up.
/// </summary>
public record HomeCheckReportSubmitted(string Outcome, string Notes);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class SubmitHomeCheckReportEndpoint
{
    /// <summary>A report comes from the volunteer who took the visit.</summary>
    public static ProblemDetails Validate(HomeCheck homeCheck)
        => homeCheck.Status == HomeCheckStatus.Accepted
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "Nobody has accepted this home check", Status = 400 };

    [WolverinePost("/api/submit-home-check-report")]
    [EmptyResponse]
    public static HomeCheckReportSubmitted Post(SubmitHomeCheckReport command, [WriteModel] HomeCheck homeCheck)
        => new(command.Outcome, command.Notes);
}
