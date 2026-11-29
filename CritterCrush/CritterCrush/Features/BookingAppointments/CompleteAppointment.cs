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
/// the command of CompleteAppointment.
/// </summary>
public record CompleteAppointment(AppointmentId Id);

/// <summary>
/// emitted by CompleteAppointment: the visit happened. consumed by AppointmentsQueue, MyAppointments.
/// </summary>
public record AppointmentCompleted(Guid OwnerId, Guid ShelterId, DateTimeOffset CompletedAt) : IOwnerEvent, IShelterEvent;

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class CompleteAppointmentEndpoint
{
    /// <summary>A visit that happened was a visit somebody agreed to.</summary>
    public static ProblemDetails Validate(Appointment appointment)
        => appointment.Status == AppointmentStatus.Confirmed ? WolverineContinue.NoProblems : new ProblemDetails { Detail = "This appointment has not been confirmed", Status = 400 };

    [WolverinePost("/api/complete-appointment")]
    [EmptyResponse]
    public static AppointmentCompleted Post(CompleteAppointment command, [WriteModel] Appointment appointment)
        => new(appointment.OwnerId, appointment.ShelterId, DateTimeOffset.UtcNow);
}
