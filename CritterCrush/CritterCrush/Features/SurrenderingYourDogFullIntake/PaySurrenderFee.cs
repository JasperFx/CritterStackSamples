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
/// the command of PaySurrenderFee: the owner pays the surrender fee, or the shelter waives it.
/// </summary>
public record PaySurrenderFee(SurrenderId Id, decimal FeeAmount, bool FeeWaived);

/// <summary>
/// emitted by PaySurrenderFee.
/// </summary>
public record SurrenderFeePaid(decimal FeeAmount, bool FeeWaived);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing surrender is Wolverine's own 404, before Validate runs.
/// </summary>
public static class PaySurrenderFeeEndpoint
{
    public static ProblemDetails Validate(PaySurrenderFee command, Surrender surrender)
    {
        if (IntakeGuards.OpenIntake(surrender) is { } refused) return refused;

        if (surrender.FeeSettled)
            return new ProblemDetails { Detail = "The surrender fee is already settled", Status = 400 };

        if (command.FeeAmount < 0)
            return new ProblemDetails { Detail = "A fee cannot be negative", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/pay-surrender-fee")]
    [EmptyResponse]
    public static SurrenderFeePaid Post(PaySurrenderFee command, [WriteModel] Surrender surrender)
        => new(command.FeeAmount, command.FeeWaived);
}
