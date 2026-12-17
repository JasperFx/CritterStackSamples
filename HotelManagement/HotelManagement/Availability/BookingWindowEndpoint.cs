using Marten;
using Marten.AspNetCore;
using Wolverine.Http;

namespace HotelManagement.Availability;

public static class BookingWindowEndpoint
{
    // 404 until the first week is extended
    [WolverineGet("/api/booking-window")]
    public static StreamOne<BookingWindow> Get(IQuerySession session)
        => new(session.Query<BookingWindow>().Where(x => x.Id == BookingWindow.TheWindow));
}
