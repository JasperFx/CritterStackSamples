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
/// the command of RequestReschedule: the counterparty asks for a different time.
/// </summary>
public record RequestReschedule(AppointmentId Id, DateTimeOffset RequestedFor, string Reason);

/// <summary>
/// emitted by RequestReschedule.
/// </summary>
public record AppointmentRescheduleRequested(Guid OwnerId, Guid ShelterId, DateTimeOffset RequestedFor, string Reason) : IOwnerEvent, IShelterEvent;

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class RequestRescheduleEndpoint
{
    /// <summary>Only an appointment that is still going to happen can be moved.</summary>
    public static ProblemDetails Validate(Appointment appointment)
        => appointment.IsClosed ? new ProblemDetails { Detail = "This appointment is already closed", Status = 400 } : WolverineContinue.NoProblems;

    [WolverinePost("/api/request-reschedule")]
    [EmptyResponse]
    public static AppointmentRescheduleRequested Post(RequestReschedule command, [WriteModel] Appointment appointment)
        => new(appointment.OwnerId, appointment.ShelterId, command.RequestedFor, command.Reason);
}
