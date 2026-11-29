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
/// the command of CancelAppointment.
/// </summary>
public record CancelAppointment(AppointmentId Id, string Reason);

/// <summary>
/// emitted by CancelAppointment: the appointment will not happen. WasConfirmed rides along because the counting views cannot otherwise know which bucket it was in, and the aggregate is the only place that knows. consumed by AppointmentsQueue, MyAppointments.
/// </summary>
public record AppointmentCancelled(Guid OwnerId, Guid ShelterId, bool WasConfirmed, string Reason) : IOwnerEvent, IShelterEvent;

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class CancelAppointmentEndpoint
{
    /// <summary>An appointment that is still going to happen is the only one worth cancelling.</summary>
    public static ProblemDetails Validate(Appointment appointment)
        => appointment.IsClosed ? new ProblemDetails { Detail = "This appointment is already closed", Status = 400 } : WolverineContinue.NoProblems;

    [WolverinePost("/api/cancel-appointment")]
    [EmptyResponse]
    public static AppointmentCancelled Post(CancelAppointment command, [WriteModel] Appointment appointment)
        => new(appointment.OwnerId, appointment.ShelterId, appointment.Status == AppointmentStatus.Confirmed, command.Reason);
}
