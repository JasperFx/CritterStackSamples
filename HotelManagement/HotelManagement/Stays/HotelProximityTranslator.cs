namespace HotelManagement.Stays;

/// <summary>A guest's phone reports where it is. From outside the domain.</summary>
public record PositionUpdated(string Email, double Latitude, double Longitude, DateTimeOffset Timestamp);

/// <summary>A checked-in guest was seen away from the hotel. Tagged with the guest's email.</summary>
public record GuestLeftHotel(string Email, DateTimeOffset DepartedAt);

/// <summary>A guest who had left was seen at the hotel again. Tagged with the guest's email.</summary>
public record GuestArrivedAtHotel(string Email, DateTimeOffset ArrivedAt);

/// <summary>The state the Hotel Proximity Translator decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class PresenceDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }
}
