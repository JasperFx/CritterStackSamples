// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDog;

/// <summary>
/// the command of SubmitAdditionalSurrenderDetails. The board gives it no body, matching Review Surrender Request.
/// </summary>
public record SubmitAdditionalSurrenderDetails(SurrenderId Id);

/// <summary>
/// emitted by SubmitAdditionalSurrenderDetails: the member answered, and the request awaits its decision again.
/// </summary>
public record AdditionalSurrenderDetailsSubmitted(DateTimeOffset SubmittedAt);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing request is Wolverine's own 404, before Validate runs.
/// </summary>
public static class SubmitAdditionalSurrenderDetailsEndpoint
{
    public static ProblemDetails Validate(Surrender surrender)
        => surrender.Status == SurrenderStatus.AdditionalDetailsRequested
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "No additional details were requested", Status = 400 };

    [WolverinePost("/api/submit-additional-surrender-details")]
    [EmptyResponse]
    public static AdditionalSurrenderDetailsSubmitted Post(SubmitAdditionalSurrenderDetails command, [WriteModel] Surrender surrender)
        => new(DateTimeOffset.UtcNow);
}
