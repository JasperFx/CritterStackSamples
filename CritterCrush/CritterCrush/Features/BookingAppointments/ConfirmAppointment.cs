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
/// the command of ConfirmAppointment.
/// </summary>
public record ConfirmAppointment(AppointmentId Id);

/// <summary>
/// emitted by ConfirmAppointment: the counterparty accepted the proposed time. consumed by AppointmentsQueue, MyAppointments.
/// </summary>
public record AppointmentConfirmed(Guid OwnerId, Guid ShelterId, DateTimeOffset ConfirmedAt) : IOwnerEvent, IShelterEvent;

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ConfirmAppointmentEndpoint
{
    /// <summary>Only a proposal can be confirmed; every other state has its own reason why not.</summary>
    public static ProblemDetails Validate(Appointment appointment)
        => appointment.Status switch
        {
            AppointmentStatus.Proposed => WolverineContinue.NoProblems,
            AppointmentStatus.Cancelled => new ProblemDetails { Detail = "This appointment was cancelled", Status = 400 },
            AppointmentStatus.Confirmed => new ProblemDetails { Detail = "This appointment is already confirmed", Status = 400 },
            _ => new ProblemDetails { Detail = "This appointment is already closed", Status = 400 }
        };

    [WolverinePost("/api/confirm-appointment")]
    [EmptyResponse]
    public static AppointmentConfirmed Post(ConfirmAppointment command, [WriteModel] Appointment appointment)
        => new(appointment.OwnerId, appointment.ShelterId, DateTimeOffset.UtcNow);
}
