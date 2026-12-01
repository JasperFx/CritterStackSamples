// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.SurrenderingYourDog;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// the command of FlagForOutcomeReview: after a behavior test, the dog's outcome goes to review.
/// </summary>
public record FlagForOutcomeReview(SurrenderId Id, Guid DogId, string Reason, string FlaggedBy);

/// <summary>
/// emitted by FlagForOutcomeReview. The board gives the event no fields; the reason and who flagged it are the record.
/// </summary>
public record OutcomeReviewFlagged(string Reason, string FlaggedBy);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing surrender is Wolverine's own 404, before Validate runs.
/// </summary>
public static class FlagForOutcomeReviewEndpoint
{
    public static ProblemDetails Validate(Surrender surrender)
    {
        if (surrender.IsIntakeFinished)
            return new ProblemDetails { Detail = "This intake is finished", Status = 400 };

        if (surrender.SuitableForRehoming is null)
            return new ProblemDetails { Detail = "The dog has not had a behavior test", Status = 400 };

        if (surrender.FlaggedForOutcomeReview)
            return new ProblemDetails { Detail = "This dog is already flagged for outcome review", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/flag-for-outcome-review")]
    [EmptyResponse]
    public static OutcomeReviewFlagged Post(FlagForOutcomeReview command, [WriteModel] Surrender surrender)
        => new(command.Reason, command.FlaggedBy);
}
