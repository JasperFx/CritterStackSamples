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
/// the command of RecordEuthanasiaOutcome: the outcome of a review, authorized by a veterinarian.
/// </summary>
public record RecordEuthanasiaOutcome(SurrenderId Id, Guid DogId, string Reason, string AuthorizedBy);

/// <summary>
/// emitted by RecordEuthanasiaOutcome: the intake is finished. The board cascades it into ShelterManagingListings'
/// Remove Dog Listing (reason euthanized), which is not a board slice and is not built here.
/// </summary>
public record EuthanasiaRecorded(string Reason, string AuthorizedBy);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing surrender is Wolverine's own 404, before Validate runs.
/// </summary>
public static class RecordEuthanasiaOutcomeEndpoint
{
    public static ProblemDetails Validate(Surrender surrender)
    {
        if (surrender.IsIntakeFinished)
            return new ProblemDetails { Detail = "This intake is finished", Status = 400 };

        if (!surrender.FlaggedForOutcomeReview)
            return new ProblemDetails { Detail = "The dog is not flagged for outcome review", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/record-euthanasia-outcome")]
    [EmptyResponse]
    public static EuthanasiaRecorded Post(RecordEuthanasiaOutcome command, [WriteModel] Surrender surrender)
        => new(command.Reason, command.AuthorizedBy);
}
