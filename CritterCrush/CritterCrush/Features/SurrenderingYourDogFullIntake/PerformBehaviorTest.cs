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
/// the command of PerformBehaviorTest. As for the health check, the findings are the tester's to report.
/// </summary>
public record PerformBehaviorTest(SurrenderId Id, Guid DogId, string PerformedBy, bool SuitableForRehoming, string BehaviorNotes);

/// <summary>
/// emitted by PerformBehaviorTest: whether the dog can be rehomed decides between Finalize Ownership Transfer and
/// Flag For Outcome Review.
/// </summary>
public record BehaviorTestCompleted(bool SuitableForRehoming, string BehaviorNotes, string PerformedBy);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing surrender is Wolverine's own 404, before Validate runs.
/// </summary>
public static class PerformBehaviorTestEndpoint
{
    public static ProblemDetails Validate(Surrender surrender)
        => IntakeGuards.OpenIntake(surrender) ?? WolverineContinue.NoProblems;

    [WolverinePost("/api/perform-behavior-test")]
    [EmptyResponse]
    public static BehaviorTestCompleted Post(PerformBehaviorTest command, [WriteModel] Surrender surrender)
        => new(command.SuitableForRehoming, command.BehaviorNotes, command.PerformedBy);
}
