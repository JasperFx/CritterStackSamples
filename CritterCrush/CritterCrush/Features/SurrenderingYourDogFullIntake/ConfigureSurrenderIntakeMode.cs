// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.TheShelterRescueOrgSigningUp;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// the command of ConfigureSurrenderIntakeMode.
/// </summary>
public record ConfigureSurrenderIntakeMode(ShelterId Id, string Mode);

/// <summary>
/// emitted by ConfigureSurrenderIntakeMode.
/// </summary>
public record SurrenderIntakeModeConfigured(string Mode);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ConfigureSurrenderIntakeMode'.
// It is yours now: the scaffold never writes to this class again.
public static class ConfigureSurrenderIntakeModeEndpoint
{
    public static ProblemDetails Validate(ConfigureSurrenderIntakeMode command, Shelter shelter)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/configure-surrender-intake-mode")]
    [EmptyResponse]
    public static SurrenderIntakeModeConfigured? Post(
        ConfigureSurrenderIntakeMode command,
        [WriteModel] Shelter shelter)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new SurrenderIntakeModeConfigured(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Shelter?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: ConfigureSurrenderIntakeMode");
    }
}
