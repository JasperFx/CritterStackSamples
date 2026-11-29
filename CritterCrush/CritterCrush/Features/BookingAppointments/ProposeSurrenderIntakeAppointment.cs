// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using CritterCrush;
using System;
using Wolverine;
using Wolverine.Persistence;

namespace CritterCrush.BookingAppointments;

/// <summary>
/// the command of ProposeSurrenderIntakeAppointment.
/// </summary>
public record ProposeSurrenderIntakeAppointment;

/// <summary>
/// emitted by ProposeSurrenderIntakeAppointment.
/// consumed by AppointmentsQueue.
/// </summary>
public record SurrenderIntakeAppointmentProposed;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ProposeSurrenderIntakeAppointment'.
// It is yours now: the scaffold never writes to this class again.
public static class ProposeSurrenderIntakeAppointmentHandler
{
    public static StartStream Handle(ProposeSurrenderIntakeAppointment command)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new AppointmentId(Guid.CreateVersion7());
        //     return Storage.StartStream<Appointment>(id.Value, new SurrenderIntakeAppointmentProposed(...));
        throw new NotImplementedException("TODO: ProposeSurrenderIntakeAppointment");
    }
}
