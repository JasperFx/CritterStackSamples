// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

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
/// emitted by RecordAppointmentNoShow.
/// </summary>
public record AppointmentNoShowRecorded;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RecordAppointmentNoShow'.
// It is yours now: the scaffold never writes to this class again.
public static class RecordAppointmentNoShowEndpoint
{
    public static ProblemDetails Validate(RecordAppointmentNoShow command, Appointment appointment)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/record-appointment-no-show")]
    [EmptyResponse]
    public static AppointmentNoShowRecorded? Post(RecordAppointmentNoShow command, [WriteModel] Appointment appointment)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new AppointmentNoShowRecorded(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Appointment?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: RecordAppointmentNoShow");
    }
}
