// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheShelterRescueOrgSigningUp;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// How a shelter takes in a surrendered dog. Simple is the zero value, the board's safe default: a shelter that never
/// configured one keeps SurrenderingYourDog's Request, Review, Accept or Decline. FullIntake opens the intake pipeline.
/// </summary>
public enum SurrenderIntakeMode
{
    Simple,
    FullIntake
}

/// <summary>
/// the command of ConfigureSurrenderIntakeMode: the shelter's staff choose the mode on the shelter's settings.
/// </summary>
public record ConfigureSurrenderIntakeMode(ShelterId Id, SurrenderIntakeMode Mode);

/// <summary>
/// emitted by ConfigureSurrenderIntakeMode, on the shelter's own stream.
/// </summary>
public record SurrenderIntakeModeConfigured(SurrenderIntakeMode Mode);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing shelter is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ConfigureSurrenderIntakeModeEndpoint
{
    /// <summary>A shelter's settings exist once its account does.</summary>
    public static ProblemDetails Validate(Shelter shelter)
        => shelter.IsActive
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "This shelter account is not active", Status = 400 };

    [WolverinePost("/api/configure-surrender-intake-mode")]
    [EmptyResponse]
    public static SurrenderIntakeModeConfigured Post(ConfigureSurrenderIntakeMode command, [WriteModel] Shelter shelter)
        => new(command.Mode);
}
