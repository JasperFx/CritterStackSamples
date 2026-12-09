using JasperFx.Events.EventModeling;
using HotelManagement.Infrastructure;
using JasperFx.Events.Tags;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Availability;

/// <summary>A clock outside the domain says a week has gone by.</summary>
public record WeekElapsed(DateOnly OccurredAt);

/// <summary>Extend the rolling booking window for the week of <see cref="WeekOf"/>.</summary>
public record ExtendBookingWindow(DateOnly WeekOf);

/// <summary>The booking window now runs from <see cref="WeekOf"/> through <see cref="RequiredThrough"/>. Tagged with the week.</summary>
public record BookingWindowExtended(DateOnly WeekOf, DateOnly RequiredThrough);

/// <summary>The state Extend Booking Window decides on: has this week been extended already?</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class BookingWindowDecision
{
    public bool Extended { get; private set; }

    public void Apply(BookingWindowExtended e) => Extended = true;
}

/// <summary>Translates the weekly clock's tick into the command for the week it falls in: every tick in one ISO week names its Monday.</summary>
public static class WeekElapsedHandler
{
    public static ExtendBookingWindow Handle(WeekElapsed tick) => new(HotelPolicy.MondayOf(tick.OccurredAt));
}

// A command a translated tick sends, so the Event Model's slice is a Command, not the Automation Wolverine would guess
[SlicePattern(SlicePattern.Command)]
public static class ExtendBookingWindowHandler
{
    public static EventTagQuery Load(ExtendBookingWindow command)
        => EventTagQuery.For(BookingWeek.Of(command.WeekOf)).AndEventsOfType<BookingWindowExtended>();

    // A clock that delivers twice is normal for an external feed: the repeat is ignored, not refused. A DCB handler
    // returns no event as an empty sequence: a null single event would be appended as null
    public static IEnumerable<object> Handle(ExtendBookingWindow command, [DcbModel] BookingWindowDecision? decision)
    {
        if (decision is { Extended: true }) yield break;

        yield return new BookingWindowExtended(command.WeekOf, command.WeekOf.AddDays(HotelPolicy.BookingHorizonDays));
    }
}
