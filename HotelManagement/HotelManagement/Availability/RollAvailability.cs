using JasperFx.Events;
using JasperFx.Events.Tags;
using HotelManagement.Rooms;
using Wolverine.Attributes;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Availability;

public record RollAvailability(RoomNumber RoomNumber, string RoomType, int Capacity, decimal NightlyRate,
    DateOnly FromNight, DateOnly ThroughNight);

public record AvailabilityRolled([property: DcbTag] RoomNumber RoomNumber, string RoomType, int Capacity,
    decimal NightlyRate, DateOnly FromNight, DateOnly ThroughNight, DateTimeOffset RolledAt);

public static class RollAvailabilityHandler
{
    public static EventTagQuery Load(RollAvailability command)
        => EventTagQuery.For(command.RoomNumber).AndEventsOfType<RoomAdded, AvailabilityRolled>();

    // Only the Maintainer issues RollAvailability, so its refusal records nothing rather than failing: the
    // Maintainer read its list a moment before, and that race is normal. A repeated roll changes nothing either
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static AvailabilityRolled? Handle(RollAvailability command, [DcbModel] RollAvailabilityDecision? decision,
        TimeProvider time, ILogger<RollAvailability> logger)
    {
        if (decision is not { Added: true })
        {
            logger.LogDebug("Room {RoomNumber} was never added: nothing to roll", command.RoomNumber);
            return null;
        }

        if (decision.SeededThrough >= command.ThroughNight) return null;

        return new AvailabilityRolled(command.RoomNumber, command.RoomType, command.Capacity, command.NightlyRate,
            command.FromNight, command.ThroughNight, time.GetUtcNow());
    }
}
