using Marten;
using Marten.AspNetCore;
using Wolverine.Http;

namespace HotelManagement.Bookings;

public static class BookingLookupEndpoint
{
    // The Check-in Screen fills in the room number for the booking id the guest typed
    [WolverineGet("/api/bookings/{bookingId}/room")]
    public static StreamOne<BookingLookup> Get(Guid bookingId, IQuerySession session)
        => new(session.Query<BookingLookup>().Where(x => x.Id == bookingId));
}
