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
/// the command of CompleteAppointment.
/// </summary>
public record CompleteAppointment(AppointmentId Id);

/// <summary>
/// emitted by CompleteAppointment.
/// </summary>
public record AppointmentCompleted;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'CompleteAppointment'.
// It is yours now: the scaffold never writes to this class again.
public static class CompleteAppointmentEndpoint
{
    public static ProblemDetails Validate(CompleteAppointment command, Appointment appointment)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/complete-appointment")]
    [EmptyResponse]
    public static AppointmentCompleted? Post(CompleteAppointment command, [WriteModel] Appointment appointment)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new AppointmentCompleted(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Appointment?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: CompleteAppointment");
    }
}
