using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Bookings;

// Howard Dierking's examples for 'view-booking-lookup' (domain-source/slices/view-booking-lookup.md), one specification each
[BobcatFeature("BookingLookup")]
[BobcatSlice(SliceType = typeof(BookingLookup))]
public class booking_lookup_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Maps a booking to its room")]
    public async Task maps_a_booking_to_its_room()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101));


        await ThenReadModel<BookingLookup>(Ids.Booking("bk-001").Value, Specify<BookingLookup>()
                    .With(x => x.RoomNumber, new RoomNumber(101)));
    }

    [BobcatSpec(Name = "Maps each booking separately")]
    public async Task maps_each_booking_separately()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101),
                BookingHistory.Booked(bookingId: "bk-002", roomNumber: 102));


        await ThenReadModel<BookingLookup>(Ids.Booking("bk-001").Value, Specify<BookingLookup>()
                    .With(x => x.RoomNumber, new RoomNumber(101)));
        await ThenReadModel<BookingLookup>(Ids.Booking("bk-002").Value, Specify<BookingLookup>()
                    .With(x => x.RoomNumber, new RoomNumber(102)));
    }
}
