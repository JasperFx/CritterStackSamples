using Marten.Events.Aggregation;

namespace HotelManagement.Bookings;

// A booking's events land in that booking's stream (BookingId is a stream identity), so the lookup is a
// single-stream projection of it
public class BookingLookupProjection : SingleStreamProjection<BookingLookup, Guid>
{
    public BookingLookup Create(RoomBooked e) => new() { Id = e.BookingId.Value, RoomNumber = e.RoomNumber };
}
