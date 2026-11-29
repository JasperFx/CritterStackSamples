// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using CritterCrush;
using CritterCrush.VolunteeringAndHomeChecks;
using System;
using Wolverine;
using Wolverine.Persistence;

namespace CritterCrush.BookingAppointments;

/// <summary>
/// the command of ProposeHomeCheckAppointment. AssignmentId is the id a volunteer's acceptance minted, and
/// becomes the appointment's stream.
/// </summary>
public record ProposeHomeCheckAppointment(Guid AssignmentId, Guid OwnerId, Guid ShelterId, DateTimeOffset ProposedFor);

/// <summary>
/// emitted by ProposeHomeCheckAppointment: a home-check visit was proposed and awaits the owner's confirmation.
/// consumed by AppointmentsQueue, MyAppointments.
/// </summary>
public record HomeCheckAppointmentProposed(Guid OwnerId, Guid ShelterId, Guid SourceId, DateTimeOffset ScheduledFor)
    : IOwnerEvent, IShelterEvent;

/// <summary>
/// Automation slice: the trigger event comes in from another chapter and the command goes out; the command's
/// handler starts the Appointment stream. The appointment's stream id IS the id of the thing that asked for
/// it, so a redelivered trigger collides on StartStream instead of quietly booking a second visit. It is
/// safe to reuse that id only because it belongs to no other aggregate in this model: Marten's stream id
/// space is global across aggregate types.
/// </summary>
public static class ProposeHomeCheckAppointmentHandler
{
    /// <summary>The trigger: Volunteering's event, forwarded by Marten as it is appended, becomes this command.</summary>
    public static ProposeHomeCheckAppointment Handle(HomeCheckAssignmentAccepted accepted)
        => new(accepted.AssignmentId, accepted.OwnerId, accepted.ShelterId, accepted.ProposedFor);

    public static StartStream Handle(ProposeHomeCheckAppointment command)
        => Storage.StartStream<Appointment>(command.AssignmentId, new HomeCheckAppointmentProposed(
            command.OwnerId, command.ShelterId, command.AssignmentId, command.ProposedFor));
}
