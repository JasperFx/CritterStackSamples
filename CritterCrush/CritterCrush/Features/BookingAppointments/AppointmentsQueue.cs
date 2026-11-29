// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.BookingAppointments;

/// <summary>
/// the read model of AppointmentsQueue.
/// </summary>
public record AppointmentsQueue(AppointmentId Id)
{
    public static AppointmentsQueue Create(HomeCheckAppointmentProposed e)
    {
        // TODO: build the view from HomeCheckAppointmentProposed, the first event it sees
        throw new NotImplementedException("TODO: AppointmentsQueue from HomeCheckAppointmentProposed");
    }

    public static AppointmentsQueue Create(FosterHandoverAppointmentProposed e)
    {
        // TODO: build the view from FosterHandoverAppointmentProposed, the first event it sees
        throw new NotImplementedException("TODO: AppointmentsQueue from FosterHandoverAppointmentProposed");
    }

    public static AppointmentsQueue Create(SurrenderIntakeAppointmentProposed e)
    {
        // TODO: build the view from SurrenderIntakeAppointmentProposed, the first event it sees
        throw new NotImplementedException("TODO: AppointmentsQueue from SurrenderIntakeAppointmentProposed");
    }

    public AppointmentsQueue Apply(AppointmentConfirmed e)
    {
        // TODO: fold AppointmentConfirmed into the view, as a copy: this with { ... }
        return this;
    }

    public AppointmentsQueue Apply(AppointmentCompleted e)
    {
        // TODO: fold AppointmentCompleted into the view, as a copy: this with { ... }
        return this;
    }

    public AppointmentsQueue Apply(AppointmentCancelled e)
    {
        // TODO: fold AppointmentCancelled into the view, as a copy: this with { ... }
        return this;
    }

    public AppointmentsQueue Apply(AppointmentNoShowRecorded e)
    {
        // TODO: fold AppointmentNoShowRecorded into the view, as a copy: this with { ... }
        return this;
    }
}
