using Marten.Events.Projections;

namespace HotelManagement.Availability;

// One value, never moving backwards: an extension for an older week than the one held is ignored
public class BookingWindowProjection : MultiStreamProjection<BookingWindow, string>
{
    public BookingWindowProjection()
    {
        Identity<BookingWindowExtended>(_ => BookingWindow.TheWindow);
    }

    public void Apply(BookingWindowExtended e, BookingWindow window)
    {
        if (window.WeekOf != default && e.WeekOf.Monday <= window.WeekOf) return;

        window.WeekOf = e.WeekOf.Monday;
        window.RequiredThrough = e.RequiredThrough;
    }
}
