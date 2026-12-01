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
/// the command of ResubmitShelterAccountRequest: the shelter answers the issues verification found.
/// </summary>
public record ResubmitShelterAccountRequest(ShelterId Id);

/// <summary>
/// emitted by ResubmitShelterAccountRequest: the request is back in front of an admin.
/// </summary>
public record ShelterAccountRequestResubmitted;

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing request is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ResubmitShelterAccountRequestEndpoint
{
    /// <summary>A request is resubmitted in answer to issues, and only while they are open.</summary>
    public static ProblemDetails Validate(Shelter shelter)
        => shelter.Status == ShelterStatus.IssuesFound
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "This shelter account request has no verification issues to answer", Status = 400 };

    [WolverinePost("/api/resubmit-shelter-account-request")]
    [EmptyResponse]
    public static ShelterAccountRequestResubmitted Post(ResubmitShelterAccountRequest command, [WriteModel] Shelter shelter)
        => new();
}
