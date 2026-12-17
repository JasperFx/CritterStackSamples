using HotelManagement.Infrastructure;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Microsoft.Extensions.Options;
using Wolverine.Attributes;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

// From the guests' phones, outside the domain (Kafka, raw JSON)
public record PositionUpdated(GuestEmail Email, double Latitude, double Longitude, DateTimeOffset Timestamp);

public record GuestLeftHotel([property: DcbTag] GuestEmail Email, DateTimeOffset DepartedAt);

public record GuestArrivedAtHotel([property: DcbTag] GuestEmail Email, DateTimeOffset ArrivedAt);

public static class HotelProximityTranslatorHandler
{
    public static EventTagQuery Load(PositionUpdated position)
        => EventTagQuery.For(position.Email)
            .AndEventsOfType<CheckedIn, CheckedOut, GuestLeftHotel, GuestArrivedAtHotel>();

    // The feed repeats itself constantly: only a change in where a checked-in guest is gets recorded, and the time
    // is when the guest was seen, not when the report was processed
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static EventsToAppend Handle(PositionUpdated position, [DcbModel] GuestWhereabouts? whereabouts,
        IOptions<HotelSettings> settings)
    {
        var events = new EventsToAppend();
        if (whereabouts is not { IsCheckedIn: true }) return events;

        var atTheHotel = settings.Value.Grounds.Contains(position.Latitude, position.Longitude);
        if (whereabouts.AtTheHotel && !atTheHotel) events += new GuestLeftHotel(position.Email, position.Timestamp);
        if (!whereabouts.AtTheHotel && atTheHotel) events += new GuestArrivedAtHotel(position.Email, position.Timestamp);

        return events;
    }
}
