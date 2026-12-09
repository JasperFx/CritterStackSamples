using JasperFx;
using Marten.Events.Projections;
using Wolverine.Http;
using Wolverine.Persistence;

namespace HotelManagement.Bookings;

/// <summary>Which room a booking is for, so the Check-in Screen can fill it in.</summary>
public class BookingLookup
{
    [Identity] public Guid BookingId { get; set; }
    public int RoomNumber { get; set; }
}

public class BookingLookupProjection : MultiStreamProjection<BookingLookup, Guid>
{
    public BookingLookupProjection() => Identity<RoomBooked>(e => e.BookingId);

    public static BookingLookup Create(RoomBooked e) => new() { BookingId = e.BookingId, RoomNumber = e.RoomNumber };
}

public static class BookingLookupEndpoint
{
    /// <summary>The Check-in Screen fills in the room for the booking id a guest types. An unknown booking is a 404.</summary>
    [WolverineGet("/api/bookings/{bookingId}/room")]
    public static BookingLookup Get([Entity("bookingId")] BookingLookup lookup) => lookup;
}
