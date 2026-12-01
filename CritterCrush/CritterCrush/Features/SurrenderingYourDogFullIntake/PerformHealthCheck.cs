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
/// the command of PerformHealthCheck. The board puts the findings on the event only; the vet reports them here.
/// </summary>
public record PerformHealthCheck(SurrenderId Id, Guid DogId, string PerformedBy, bool VaccinesUpdated, string MicrochipStatus, bool HealthIssuesFound);

/// <summary>
/// emitted by PerformHealthCheck. PerformedBy is the command's, kept with the findings.
/// </summary>
public record HealthCheckCompleted(bool VaccinesUpdated, string MicrochipStatus, bool HealthIssuesFound, string PerformedBy);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing surrender is Wolverine's own 404, before Validate runs.
/// </summary>
public static class PerformHealthCheckEndpoint
{
    public static ProblemDetails Validate(Surrender surrender)
        => IntakeGuards.OpenIntake(surrender) ?? WolverineContinue.NoProblems;

    [WolverinePost("/api/perform-health-check")]
    [EmptyResponse]
    public static HealthCheckCompleted Post(PerformHealthCheck command, [WriteModel] Surrender surrender)
        => new(command.VaccinesUpdated, command.MicrochipStatus, command.HealthIssuesFound, command.PerformedBy);
}
