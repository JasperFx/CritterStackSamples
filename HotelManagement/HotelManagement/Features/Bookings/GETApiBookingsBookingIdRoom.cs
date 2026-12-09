using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace HotelManagement.Bookings;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'GET /api/bookings/{bookingId}/room'.
// It is yours now: the scaffold never writes to this class again.
public static class GETApiBookingsBookingIdRoomEndpoint
{
    [WolverineGet("/api/booking-lookup/{id}")]
    public static BookingLookup Get([Entity] BookingLookup bookingLookup)
    {
        // A query changes no state. Shape the response here if it is not what was read
        return bookingLookup;
    }
}
