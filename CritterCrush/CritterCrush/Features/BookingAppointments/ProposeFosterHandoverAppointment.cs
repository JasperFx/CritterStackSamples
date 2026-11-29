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
/// Inbound integration contract: DogPlacedInFoster arrives from the FosteringADog chapter, which this model
/// does not build, so this is the boundary's own copy of its shape. Version it rather than edit it.
/// </summary>
public record DogPlacedInFoster(Guid FosterApplicationId, Guid OwnerId, Guid ShelterId, DateTimeOffset ProposedFor);

/// <summary>
/// the command of ProposeFosterHandoverAppointment. FosterApplicationId becomes the appointment's stream.
/// </summary>
public record ProposeFosterHandoverAppointment(Guid FosterApplicationId, Guid OwnerId, Guid ShelterId, DateTimeOffset ProposedFor);

/// <summary>
/// emitted by ProposeFosterHandoverAppointment: a handover was proposed and awaits the foster carer's confirmation.
/// consumed by AppointmentsQueue, MyAppointments.
/// </summary>
public record FosterHandoverAppointmentProposed(Guid OwnerId, Guid ShelterId, Guid SourceId, DateTimeOffset ScheduledFor)
    : IOwnerEvent, IShelterEvent;

/// <summary>
/// Automation slice: the trigger event comes in from another chapter and the command goes out; the command's
/// handler starts the Appointment stream. The appointment's stream id IS the id of the thing that asked for
/// it, so a redelivered trigger collides on StartStream instead of quietly booking a second visit. It is
/// safe to reuse that id only because it belongs to no other aggregate in this model: Marten's stream id
/// space is global across aggregate types.
/// </summary>
public static class ProposeFosterHandoverAppointmentHandler
{
    public static ProposeFosterHandoverAppointment Handle(DogPlacedInFoster placed)
        => new(placed.FosterApplicationId, placed.OwnerId, placed.ShelterId, placed.ProposedFor);

    public static StartStream Handle(ProposeFosterHandoverAppointment command)
        => Storage.StartStream<Appointment>(command.FosterApplicationId, new FosterHandoverAppointmentProposed(
            command.OwnerId, command.ShelterId, command.FosterApplicationId, command.ProposedFor));
}
