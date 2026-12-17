using HotelManagement.Infrastructure;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Microsoft.Extensions.Options;
using Wolverine.Attributes;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Availability;

// From the weekly clock, outside the domain (Kafka, raw JSON)
public record WeekElapsed(DateOnly OccurredAt);

public record BookingWindowExtended([property: DcbTag] BookingWeek WeekOf, DateOnly RequiredThrough);

public static class ExtendBookingWindowHandler
{
    // Every tick within one ISO week names that week's Monday
    public static BookingWeek WeekOf(DateOnly occurredAt)
        => new(occurredAt.AddDays(-(((int)occurredAt.DayOfWeek + 6) % 7)));

    public static EventTagQuery Load(WeekElapsed tick)
        => EventTagQuery.For(WeekOf(tick.OccurredAt)).AndEventsOfType<BookingWindowExtended>();

    // A clock that delivers twice is normal: a week already extended records nothing. An older week arriving late is
    // not refused here; the Booking Window keeps the latest week
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static BookingWindowExtended? Handle(WeekElapsed tick, [DcbModel] BookingWindowDecision? decision,
        IOptions<HotelSettings> settings)
    {
        if (decision is { Extended: true }) return null;

        var weekOf = WeekOf(tick.OccurredAt);
        return new BookingWindowExtended(weekOf, weekOf.Monday.AddDays(settings.Value.BookingWindowDays));
    }
}
