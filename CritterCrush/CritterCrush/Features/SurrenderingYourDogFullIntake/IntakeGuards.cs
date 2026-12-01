// Written by hand: the guard every intake step shares.

using CritterCrush.SurrenderingYourDog;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// The pipeline's staff steps work on a surrender a FullIntake shelter accepted, until the intake finishes. A Simple
/// shelter's acceptance closed the request, so none of them applies to it.
/// </summary>
public static class IntakeGuards
{
    public static ProblemDetails? OpenIntake(Surrender surrender)
    {
        if (surrender.IsIntakeFinished)
            return new ProblemDetails { Detail = "This intake is finished", Status = 400 };

        if (!surrender.IsIntakeOpen)
            return new ProblemDetails { Detail = "This surrender has no intake in progress", Status = 400 };

        return null;
    }
}
