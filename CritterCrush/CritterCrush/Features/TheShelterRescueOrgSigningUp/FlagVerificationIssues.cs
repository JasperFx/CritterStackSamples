// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of FlagVerificationIssues: an admin's verification review found something missing.
/// </summary>
public record FlagVerificationIssues(ShelterId Id, string Reason);

/// <summary>
/// emitted by FlagVerificationIssues: the request goes back to the shelter with the reason.
/// </summary>
public record VerificationIssuesFound(string Reason);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing request is Wolverine's own 404, before Validate runs.
/// </summary>
public static class FlagVerificationIssuesEndpoint
{
    /// <summary>Only a request waiting on verification can be flagged, first time or after a resubmission.</summary>
    public static ProblemDetails Validate(Shelter shelter)
        => shelter.IsAwaitingVerification
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "This shelter account request is not awaiting verification", Status = 400 };

    [WolverinePost("/api/flag-verification-issues")]
    [EmptyResponse]
    public static VerificationIssuesFound Post(FlagVerificationIssues command, [WriteModel] Shelter shelter)
        => new(command.Reason);
}
