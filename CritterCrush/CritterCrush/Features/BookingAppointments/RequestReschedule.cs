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
/// the command of RequestReschedule.
/// </summary>
public record RequestReschedule(AppointmentId Id);

/// <summary>
/// emitted by RequestReschedule.
/// </summary>
public record AppointmentRescheduleRequested;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RequestReschedule'.
// It is yours now: the scaffold never writes to this class again.
public static class RequestRescheduleEndpoint
{
    public static ProblemDetails Validate(RequestReschedule command, Appointment appointment)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/request-reschedule")]
    [EmptyResponse]
    public static AppointmentRescheduleRequested? Post(RequestReschedule command, [WriteModel] Appointment appointment)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new AppointmentRescheduleRequested(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Appointment?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: RequestReschedule");
    }
}
