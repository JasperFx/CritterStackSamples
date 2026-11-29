// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.BookingAppointments;

/// <summary>
/// the command of RescheduleAppointment: the shelter moves the appointment to the time that was asked for.
/// </summary>
public record RescheduleAppointment(AppointmentId Id, DateTimeOffset ScheduledFor);

/// <summary>
/// emitted by RescheduleAppointment.
/// </summary>
public record AppointmentRescheduled(Guid OwnerId, Guid ShelterId, DateTimeOffset ScheduledFor) : IOwnerEvent, IShelterEvent;

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class RescheduleAppointmentEndpoint
{
    /// <summary>
    /// The board draws Reschedule only downstream of Request Reschedule, so a move nobody asked for is refused.
    /// Whether the shelter may move an appointment unilaterally is the board's open question, not this code's
    /// to settle.
    /// </summary>
    public static ProblemDetails Validate(Appointment appointment)
    {
        if (appointment.IsClosed) return new ProblemDetails { Detail = "This appointment is already closed", Status = 400 };

        return appointment.RescheduleRequested
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "Nobody asked to move this appointment", Status = 400 };
    }

    [WolverinePost("/api/reschedule-appointment")]
    [EmptyResponse]
    public static AppointmentRescheduled Post(RescheduleAppointment command, [WriteModel] Appointment appointment)
        => new(appointment.OwnerId, appointment.ShelterId, command.ScheduledFor);
}
