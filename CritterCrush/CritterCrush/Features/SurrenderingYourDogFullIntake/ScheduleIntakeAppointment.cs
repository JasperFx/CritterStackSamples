// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.SurrenderingYourDog;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// the command of ScheduleIntakeAppointment.
/// </summary>
public record ScheduleIntakeAppointment(SurrenderId Id, DateTimeOffset AppointmentDate);

/// <summary>
/// emitted by ScheduleIntakeAppointment.
/// </summary>
public record IntakeAppointmentScheduled(DateTimeOffset AppointmentDate);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ScheduleIntakeAppointment'.
// It is yours now: the scaffold never writes to this class again.
public static class ScheduleIntakeAppointmentEndpoint
{
    public static ProblemDetails Validate(ScheduleIntakeAppointment command, Surrender surrender)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/schedule-intake-appointment")]
    [EmptyResponse]
    public static IntakeAppointmentScheduled? Post(ScheduleIntakeAppointment command, [WriteModel] Surrender surrender)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new IntakeAppointmentScheduled(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Surrender?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: ScheduleIntakeAppointment");
    }
}
