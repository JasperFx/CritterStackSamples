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
/// the command of ConfirmAppointment.
/// </summary>
public record ConfirmAppointment(AppointmentId Id);

/// <summary>
/// emitted by ConfirmAppointment.
/// </summary>
public record AppointmentConfirmed;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ConfirmAppointment'.
// It is yours now: the scaffold never writes to this class again.
public static class ConfirmAppointmentEndpoint
{
    public static ProblemDetails Validate(ConfirmAppointment command, Appointment appointment)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/confirm-appointment")]
    [EmptyResponse]
    public static AppointmentConfirmed? Post(ConfirmAppointment command, [WriteModel] Appointment appointment)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new AppointmentConfirmed(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Appointment?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: ConfirmAppointment");
    }
}
