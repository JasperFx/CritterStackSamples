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
}
