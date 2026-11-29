// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;

namespace CritterCrush.BookingAppointments;

/// <summary>
/// What an appointment is FOR. Three automations propose appointments; the kind is how the queue and the
/// owner's page tell them apart, and <see cref="Appointment.SourceId"/> points back at the thing that asked.
/// </summary>
public enum AppointmentKind
{
    HomeCheck,
    FosterHandover,
    SurrenderIntake
}

public enum AppointmentStatus
{
    Proposed,
    Confirmed,
    Completed,
    Cancelled,
    NoShow
}

/// <summary>
/// the stream started by ProposeHomeCheckAppointment, ProposeFosterHandoverAppointment, ProposeSurrenderIntakeAppointment.
/// the aggregate behind ConfirmAppointment, RequestReschedule, RescheduleAppointment, CompleteAppointment, CancelAppointment, RecordAppointmentNoShow.
/// </summary>
public class Appointment
{
    public AppointmentId Id { get; set; }
    public Guid OwnerId { get; set; }
    public Guid ShelterId { get; set; }
    public AppointmentKind Kind { get; set; }
    public Guid SourceId { get; set; }
    public DateTimeOffset ScheduledFor { get; set; }
    public AppointmentStatus Status { get; set; }
    public bool RescheduleRequested { get; set; }

    /// <summary>Nothing more can happen to it. The guards that say "already closed" mean this.</summary>
    public bool IsClosed => Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow;

    public void Apply(FosterHandoverAppointmentProposed e)
        => proposedAs(AppointmentKind.FosterHandover, e.OwnerId, e.ShelterId, e.SourceId, e.ScheduledFor);

    public void Apply(HomeCheckAppointmentProposed e)
        => proposedAs(AppointmentKind.HomeCheck, e.OwnerId, e.ShelterId, e.SourceId, e.ScheduledFor);

    public void Apply(SurrenderIntakeAppointmentProposed e)
        => proposedAs(AppointmentKind.SurrenderIntake, e.OwnerId, e.ShelterId, e.SourceId, e.ScheduledFor);

    public void Apply(AppointmentCancelled e) => Status = AppointmentStatus.Cancelled;

    public void Apply(AppointmentCompleted e) => Status = AppointmentStatus.Completed;

    public void Apply(AppointmentConfirmed e)
    {
        // The generated specs arrange a confirmation on its own, with nothing proposed first, so the
        // routing ids are taken from whichever event carries them.
        OwnerId = e.OwnerId;
        ShelterId = e.ShelterId;
        Status = AppointmentStatus.Confirmed;
    }

    public void Apply(AppointmentNoShowRecorded e) => Status = AppointmentStatus.NoShow;

    public void Apply(AppointmentRescheduleRequested e)
    {
        OwnerId = e.OwnerId;
        ShelterId = e.ShelterId;
        RescheduleRequested = true;
    }

    public void Apply(AppointmentRescheduled e)
    {
        ScheduledFor = e.ScheduledFor;

        // The request is answered by the move, so a second move needs a second request. Leaving this set
        // would let one request authorise every future reschedule.
        RescheduleRequested = false;
    }

    private void proposedAs(AppointmentKind kind, Guid ownerId, Guid shelterId, Guid sourceId, DateTimeOffset scheduledFor)
    {
        Kind = kind;
        OwnerId = ownerId;
        ShelterId = shelterId;
        SourceId = sourceId;
        ScheduledFor = scheduledFor;
        Status = AppointmentStatus.Proposed;
    }
}
