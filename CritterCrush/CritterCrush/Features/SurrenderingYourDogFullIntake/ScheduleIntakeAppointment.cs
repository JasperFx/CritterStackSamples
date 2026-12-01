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
/// the command of ScheduleIntakeAppointment: the staff set the day the dog comes in. Not BookingAppointments' proposed
/// surrender intake appointment, which SurrenderingYourDog's review books; this one is the pipeline's own date.
/// </summary>
public record ScheduleIntakeAppointment(SurrenderId Id, DateTimeOffset AppointmentDate);

/// <summary>
/// emitted by ScheduleIntakeAppointment: the dog leaves the waiting list. Scheduling again moves the date.
/// </summary>
public record IntakeAppointmentScheduled(DateTimeOffset AppointmentDate);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing surrender is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ScheduleIntakeAppointmentEndpoint
{
    public static ProblemDetails Validate(Surrender surrender)
        => IntakeGuards.OpenIntake(surrender) ?? WolverineContinue.NoProblems;

    [WolverinePost("/api/schedule-intake-appointment")]
    [EmptyResponse]
    public static IntakeAppointmentScheduled Post(ScheduleIntakeAppointment command, [WriteModel] Surrender surrender)
        => new(command.AppointmentDate);
}
