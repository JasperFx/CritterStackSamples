using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Bookings;

[BobcatFeature("GET /api/bookings/{bookingId}/room")]
[BobcatSlice(SliceName = "GET /api/bookings/{bookingId}/room")]
public class get_api_bookings_booking_id_room_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Finds the room of the booking the guest typed")]
    public async Task finds_the_room_of_the_booking_the_guest_typed()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does
        await AfterAsyncDaemonsCatchUpAsync();
        var lookup = await WhenReading<BookingLookup>("/api/bookings/{bookingId}/room", Ids.Booking("bk-001").Value);

        ThenMatches(lookup, Specify<BookingLookup>().With(x => x.RoomNumber, new RoomNumber(101)));
    }

    [BobcatSpec(Name = "Is not found for a booking that doesn't exist")]
    public async Task is_not_found_for_a_booking_that_doesn_t_exist()
    {
        await WhenReading<BookingLookup>("/api/bookings/{bookingId}/room", Ids.Booking("bk-404").Value);

        ThenNotFound();
    }
}
