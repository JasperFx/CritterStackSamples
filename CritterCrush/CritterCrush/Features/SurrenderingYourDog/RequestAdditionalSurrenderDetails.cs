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
/// the command of RequestAdditionalSurrenderDetails.
/// </summary>
public record RequestAdditionalSurrenderDetails(SurrenderId Id, string Reason);

/// <summary>
/// emitted by RequestAdditionalSurrenderDetails: the decision waits on the member.
/// </summary>
public record AdditionalSurrenderDetailsRequested(string Reason);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing request is Wolverine's own 404, before Validate runs.
/// </summary>
public static class RequestAdditionalSurrenderDetailsEndpoint
{
    /// <summary>Details are asked for while a reviewed request awaits its decision, and asked again after an answer.</summary>
    public static ProblemDetails Validate(Surrender surrender)
    {
        if (surrender.IsDecided)
            return new ProblemDetails { Detail = "This surrender request has already been decided", Status = 400 };

        if (!surrender.IsReadyForDecision)
            return new ProblemDetails { Detail = "This surrender request is not awaiting a decision", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/request-additional-surrender-details")]
    [EmptyResponse]
    public static AdditionalSurrenderDetailsRequested Post(RequestAdditionalSurrenderDetails command, [WriteModel] Surrender surrender)
        => new(command.Reason);
}
