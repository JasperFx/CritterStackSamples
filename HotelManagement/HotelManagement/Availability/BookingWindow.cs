using Marten;
using Marten.Events.Projections;
using Wolverine.Http;

namespace HotelManagement.Availability;

/// <summary>The current booking window: one value, never a row per week.</summary>
public class BookingWindow
{
    public const string TheWindow = "current";

    public string Id { get; set; } = TheWindow;
    public DateOnly WeekOf { get; set; }
    public DateOnly RequiredThrough { get; set; }
}

/// <summary>Every extension folds into the one document. An older week arriving late is ignored.</summary>
public class BookingWindowProjection : MultiStreamProjection<BookingWindow, string>
{
    public BookingWindowProjection() => Identity<BookingWindowExtended>(_ => BookingWindow.TheWindow);

    public static BookingWindow Create(BookingWindowExtended e) => new() { WeekOf = e.WeekOf, RequiredThrough = e.RequiredThrough };

    public void Apply(BookingWindowExtended e, BookingWindow window)
    {
        if (e.WeekOf <= window.WeekOf) return;

        window.WeekOf = e.WeekOf;
        window.RequiredThrough = e.RequiredThrough;
    }
}

public static class BookingWindowEndpoint
{
    [WolverineGet("/api/booking-window")]
    public static Task<BookingWindow?> Get(IQuerySession session, CancellationToken cancellation)
        => session.LoadAsync<BookingWindow>(BookingWindow.TheWindow, cancellation);
}
