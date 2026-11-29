// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.BookingAppointments;

/// <summary>
/// the stream started by ProposeHomeCheckAppointment, ProposeFosterHandoverAppointment, ProposeSurrenderIntakeAppointment.
/// the aggregate behind ConfirmAppointment, RequestReschedule, RescheduleAppointment, CompleteAppointment, CancelAppointment, RecordAppointmentNoShow.
/// </summary>
public class Appointment
{
    public AppointmentId Id { get; set; }

    public void Apply(FosterHandoverAppointmentProposed e)
    {
        // TODO: fold FosterHandoverAppointmentProposed into the aggregate
    }

    public void Apply(HomeCheckAppointmentProposed e)
    {
        // TODO: fold HomeCheckAppointmentProposed into the aggregate
    }

    public void Apply(SurrenderIntakeAppointmentProposed e)
    {
        // TODO: fold SurrenderIntakeAppointmentProposed into the aggregate
    }

    public void Apply(AppointmentCancelled e)
    {
        // TODO: fold AppointmentCancelled into the aggregate
    }

    public void Apply(AppointmentCompleted e)
    {
        // TODO: fold AppointmentCompleted into the aggregate
    }

    public void Apply(AppointmentConfirmed e)
    {
        // TODO: fold AppointmentConfirmed into the aggregate
    }

    public void Apply(AppointmentNoShowRecorded e)
    {
        // TODO: fold AppointmentNoShowRecorded into the aggregate
    }

    public void Apply(AppointmentRescheduleRequested e)
    {
        // TODO: fold AppointmentRescheduleRequested into the aggregate
    }

    public void Apply(AppointmentRescheduled e)
    {
        // TODO: fold AppointmentRescheduled into the aggregate
    }
}
