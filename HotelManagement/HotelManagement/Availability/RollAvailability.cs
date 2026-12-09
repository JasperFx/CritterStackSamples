using JasperFx.Events.EventModeling;
using HotelManagement.Infrastructure;
using HotelManagement.Rooms;
using JasperFx.Events.Tags;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Availability;

/// <summary>Seed one room's availability across [FromNight, ThroughNight].</summary>
public record RollAvailability(int RoomNumber, string RoomType, int Capacity, decimal NightlyRate, DateOnly FromNight, DateOnly ThroughNight);

/// <summary>A room's availability was seeded across [FromNight, ThroughNight], inclusive. Tagged with the room.</summary>
public record AvailabilityRolled(int RoomNumber, string RoomType, int Capacity, decimal NightlyRate, DateOnly FromNight, DateOnly ThroughNight, DateTimeOffset RolledAt);

/// <summary>The Availability Maintainer's pass over the Booking Window and the Availability Horizon.</summary>
public record MaintainAvailability;

/// <summary>The state Roll Availability decides on: does the room exist, and how far is it seeded?</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class RollAvailabilityDecision
{
    public bool Exists { get; private set; }
    public DateOnly? SeededThrough { get; private set; }

    public void Apply(RoomAdded e) => Exists = true;

    public void Apply(AvailabilityRolled e)
    {
        if (SeededThrough is null || e.ThroughNight > SeededThrough) SeededThrough = e.ThroughNight;
    }
}

// A command the automation issues, so the Event Model's slice is a Command, not the Automation Wolverine would guess
[SlicePattern(SlicePattern.Command)]
public static class RollAvailabilityHandler
{
    public static EventTagQuery Load(RollAvailability command)
        => EventTagQuery.For(new RoomNumber(command.RoomNumber)).AndEventsOfType<RoomAdded, AvailabilityRolled>();

    public static IEnumerable<object> Handle(RollAvailability command, [DcbModel] RollAvailabilityDecision? decision, TimeProvider time)
    {
        if (decision is not { Exists: true }) throw Refusals.RoomNotFound.ToException();

        // Already seeded that far: a repeated command is harmless
        if (decision.SeededThrough >= command.ThroughNight) yield break;

        yield return new AvailabilityRolled(command.RoomNumber, command.RoomType, command.Capacity, command.NightlyRate,
            command.FromNight, command.ThroughNight, time.GetUtcNow());
    }
}
