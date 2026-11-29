// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using CritterCrush;
using System;
using Wolverine;
using Wolverine.Persistence;

namespace CritterCrush.BookingAppointments;

/// <summary>
/// Inbound integration contract: SurrenderRequestReviewed arrives from the SurrenderingYourDogFullIntake
/// chapter, which this model does not build, so this is the boundary's own copy of its shape. Version it
/// rather than edit it.
/// </summary>
public record SurrenderRequestReviewed(Guid SurrenderRequestId, Guid OwnerId, Guid ShelterId, DateTimeOffset ProposedFor);

/// <summary>
/// the command of ProposeSurrenderIntakeAppointment. SurrenderRequestId becomes the appointment's stream.
/// </summary>
public record ProposeSurrenderIntakeAppointment(Guid SurrenderRequestId, Guid OwnerId, Guid ShelterId, DateTimeOffset ProposedFor);

/// <summary>
/// emitted by ProposeSurrenderIntakeAppointment: an intake was proposed and awaits the owner's confirmation.
/// consumed by AppointmentsQueue, MyAppointments.
/// </summary>
public record SurrenderIntakeAppointmentProposed(Guid OwnerId, Guid ShelterId, Guid SourceId, DateTimeOffset ScheduledFor)
    : IOwnerEvent, IShelterEvent;

/// <summary>
/// Automation slice: the trigger event comes in from another chapter and the command goes out; the command's
/// handler starts the Appointment stream. The appointment's stream id IS the id of the thing that asked for
/// it, so a redelivered trigger collides on StartStream instead of quietly booking a second visit. It is
/// safe to reuse that id only because it belongs to no other aggregate in this model: Marten's stream id
/// space is global across aggregate types.
/// </summary>
public static class ProposeSurrenderIntakeAppointmentHandler
{
    public static ProposeSurrenderIntakeAppointment Handle(SurrenderRequestReviewed reviewed)
        => new(reviewed.SurrenderRequestId, reviewed.OwnerId, reviewed.ShelterId, reviewed.ProposedFor);

    public static StartStream Handle(ProposeSurrenderIntakeAppointment command)
        => Storage.StartStream<Appointment>(command.SurrenderRequestId, new SurrenderIntakeAppointmentProposed(
            command.OwnerId, command.ShelterId, command.SurrenderRequestId, command.ProposedFor));
}
