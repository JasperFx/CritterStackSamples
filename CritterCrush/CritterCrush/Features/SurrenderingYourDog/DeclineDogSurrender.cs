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
/// the command of DeclineDogSurrender.
/// </summary>
public record DeclineDogSurrender(SurrenderId Id, string Reason);

/// <summary>
/// emitted by DeclineDogSurrender: the shelter will not take the dog.
/// </summary>
public record DogSurrenderDeclined(string Reason);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing request is Wolverine's own 404, before Validate runs.
/// </summary>
public static class DeclineDogSurrenderEndpoint
{
    /// <summary>Declined after a review, whether or not details are still awaited; a decision is made once.</summary>
    public static ProblemDetails Validate(Surrender surrender)
    {
        if (surrender.IsDecided)
            return new ProblemDetails { Detail = "This surrender request has already been decided", Status = 400 };

        if (surrender.Status == SurrenderStatus.Requested)
            return new ProblemDetails { Detail = "This surrender request has not been reviewed", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/decline-dog-surrender")]
    [EmptyResponse]
    public static DogSurrenderDeclined Post(DeclineDogSurrender command, [WriteModel] Surrender surrender)
        => new(command.Reason);
}
