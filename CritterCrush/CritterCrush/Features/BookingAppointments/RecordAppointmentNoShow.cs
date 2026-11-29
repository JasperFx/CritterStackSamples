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
/// the command of RecordAppointmentNoShow.
/// </summary>
public record RecordAppointmentNoShow(AppointmentId Id);

/// <summary>
/// emitted by RecordAppointmentNoShow: the counterparty never arrived. consumed by AppointmentsQueue, MyAppointments.
/// </summary>
public record AppointmentNoShowRecorded(Guid OwnerId, Guid ShelterId, DateTimeOffset RecordedAt) : IOwnerEvent, IShelterEvent;

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class RecordAppointmentNoShowEndpoint
{
    /// <summary>
    /// Only a confirmed appointment can be a no-show: somebody has to have agreed to be there. Stated as the
    /// state required rather than the states excluded, so a state that is both gets told the right reason.
    /// </summary>
    public static ProblemDetails Validate(Appointment appointment)
        => appointment.Status switch
        {
            AppointmentStatus.Confirmed => WolverineContinue.NoProblems,
            AppointmentStatus.Proposed => new ProblemDetails { Detail = "This appointment has not been confirmed", Status = 400 },
            _ => new ProblemDetails { Detail = "This appointment is already closed", Status = 400 }
        };

    [WolverinePost("/api/record-appointment-no-show")]
    [EmptyResponse]
    public static AppointmentNoShowRecorded Post(RecordAppointmentNoShow command, [WriteModel] Appointment appointment)
        => new(appointment.OwnerId, appointment.ShelterId, DateTimeOffset.UtcNow);
}
