// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.SurrenderingYourDog;
using CritterCrush.TheShelterRescueOrgSigningUp;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// the command of FinalizeOwnershipTransfer: the dog becomes the shelter's. DogId and ShelterId are the board's; the
/// listing link they imply (List Dog For Adoption, ShelterManagingListings' Update Listing Status) is not built.
/// </summary>
public record FinalizeOwnershipTransfer(SurrenderId Id, Guid DogId, ShelterId ShelterId);

/// <summary>
/// emitted by FinalizeOwnershipTransfer: the intake is finished. PreviousOwnerId is the member who surrendered the dog.
/// </summary>
public record OwnershipTransferred(Guid PreviousOwnerId, DateTimeOffset TransferredAt);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing surrender is Wolverine's own 404, before Validate runs.
/// </summary>
public static class FinalizeOwnershipTransferEndpoint
{
    /// <summary>
    /// The board's example gives the passed behavior test and nothing else: a test happens only inside an open intake,
    /// so a passed one is what the transfer waits for. A dog flagged for outcome review is not transferred.
    /// </summary>
    public static ProblemDetails Validate(Surrender surrender)
    {
        if (surrender.IsIntakeFinished)
            return new ProblemDetails { Detail = "This intake is finished", Status = 400 };

        if (surrender.SuitableForRehoming is not true)
            return new ProblemDetails { Detail = "The dog has not passed a behavior test", Status = 400 };

        if (surrender.FlaggedForOutcomeReview)
            return new ProblemDetails { Detail = "This dog is flagged for outcome review", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/finalize-ownership-transfer")]
    [EmptyResponse]
    public static OwnershipTransferred Post(FinalizeOwnershipTransfer command, [WriteModel] Surrender surrender)
        => new(surrender.OwnerId, DateTimeOffset.UtcNow);
}
