using JasperFx.Events.Tags;
using System;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Availability;

/// <summary>Seed one room's availability across [FromNight, ThroughNight].</summary>
public record RollAvailability(int RoomNumber, string RoomType, int Capacity, decimal NightlyRate, DateOnly FromNight, DateOnly ThroughNight);

/// <summary>A room's availability was seeded across [FromNight, ThroughNight], inclusive. Tagged with the room.</summary>
public record AvailabilityRolled(int RoomNumber, string RoomType, int Capacity, decimal NightlyRate, DateOnly FromNight, DateOnly ThroughNight, DateTimeOffset RolledAt);

/// <summary>The Availability Maintainer's pass over the Booking Window and the Availability Horizon.</summary>
public record MaintainAvailability;

/// <summary>The state Roll Availability decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class RollAvailabilityDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(AvailabilityRolled e)
    {
        // TODO: fold AvailabilityRolled into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RollAvailability'.
// It is yours now: the scaffold never writes to this class again.
public static class RollAvailabilityHandler
{
    public static EventTagQuery Load(RollAvailability command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags RollAvailability reads");
    }

    public static AvailabilityRolled Handle(
        RollAvailability command,
        [DcbModel] RollAvailabilityDecision rollAvailabilityDecision)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var noRoomWithThatNumberExists = false;   // TODO: when is "No room with that number exists" true?
        if (noRoomWithThatNumberExists) throw new InvalidOperationException("No room with that number exists");

        // Fill this in and delete the throw -- the shape is:
        //     return new AvailabilityRolled(...);   // appended through the RollAvailabilityDecision boundary
        throw new NotImplementedException("TODO: RollAvailability");
    }
}
