// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.BookingAppointments;

/// <summary>
/// the read model of MyAppointments.
/// </summary>
public record MyAppointments(Guid Id)
{
    public static MyAppointments Create(HomeCheckAppointmentProposed e)
    {
        // TODO: build the view from HomeCheckAppointmentProposed, the first event it sees
        throw new NotImplementedException("TODO: MyAppointments from HomeCheckAppointmentProposed");
    }

    public static MyAppointments Create(FosterHandoverAppointmentProposed e)
    {
        // TODO: build the view from FosterHandoverAppointmentProposed, the first event it sees
        throw new NotImplementedException("TODO: MyAppointments from FosterHandoverAppointmentProposed");
    }

    public static MyAppointments Create(SurrenderIntakeAppointmentProposed e)
    {
        // TODO: build the view from SurrenderIntakeAppointmentProposed, the first event it sees
        throw new NotImplementedException("TODO: MyAppointments from SurrenderIntakeAppointmentProposed");
    }

    public MyAppointments Apply(AppointmentConfirmed e)
    {
        // TODO: fold AppointmentConfirmed into the view, as a copy: this with { ... }
        return this;
    }

    public MyAppointments Apply(AppointmentCompleted e)
    {
        // TODO: fold AppointmentCompleted into the view, as a copy: this with { ... }
        return this;
    }

    public MyAppointments Apply(AppointmentCancelled e)
    {
        // TODO: fold AppointmentCancelled into the view, as a copy: this with { ... }
        return this;
    }

    public MyAppointments Apply(AppointmentNoShowRecorded e)
    {
        // TODO: fold AppointmentNoShowRecorded into the view, as a copy: this with { ... }
        return this;
    }
}
