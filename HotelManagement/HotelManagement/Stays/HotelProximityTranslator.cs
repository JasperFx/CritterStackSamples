using HotelManagement.Infrastructure;
using JasperFx.Events.Tags;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

/// <summary>A guest's phone reports where it is. From outside the domain.</summary>
public record PositionUpdated(string Email, double Latitude, double Longitude, DateTimeOffset Timestamp);

/// <summary>A checked-in guest was seen away from the hotel. Tagged with the guest's email.</summary>
public record GuestLeftHotel(string Email, DateTimeOffset DepartedAt);

/// <summary>A guest who had left was seen at the hotel again. Tagged with the guest's email.</summary>
public record GuestArrivedAtHotel(string Email, DateTimeOffset ArrivedAt);

/// <summary>
/// Where a guest is: checked in when their latest Checked In has no Checked Out after it. Checking in starts them at
/// the hotel; after that their latest Guest Left Hotel or Guest Arrived at Hotel says where they are.
/// </summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class PresenceDecision
{
    public bool CheckedIn { get; private set; }
    public bool AtTheHotel { get; private set; }

    public void Apply(CheckedIn e)
    {
        CheckedIn = true;
        AtTheHotel = true;
    }

    public void Apply(CheckedOut e) => CheckedIn = false;
    public void Apply(GuestLeftHotel e) => AtTheHotel = false;
    public void Apply(GuestArrivedAtHotel e) => AtTheHotel = true;
}

#region sample_hotel_proximity_translator

/// <summary>
/// The Hotel Proximity Translator: turns a guest's position feed into changes in whether they are at the hotel, and
/// only changes. A feed repeats itself constantly; a report that changes nothing is ignored, not refused.
/// </summary>
public static class HotelProximityTranslatorHandler
{
    public static EventTagQuery Load(PositionUpdated position)
        => EventTagQuery.For(new GuestEmail(position.Email))
            .AndEventsOfType<CheckedIn, CheckedOut, GuestLeftHotel, GuestArrivedAtHotel>();

    public static IEnumerable<object> Handle(PositionUpdated position, [DcbModel] PresenceDecision? guest)
    {
        if (guest is not { CheckedIn: true }) yield break;

        var onTheGrounds = HotelPolicy.IsOnTheGrounds(position.Latitude, position.Longitude);

        // When the guest was seen, not when the report was processed
        if (guest.AtTheHotel && !onTheGrounds) yield return new GuestLeftHotel(position.Email, position.Timestamp);
        if (!guest.AtTheHotel && onTheGrounds) yield return new GuestArrivedAtHotel(position.Email, position.Timestamp);
    }
}

#endregion
