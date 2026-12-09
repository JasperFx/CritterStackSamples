namespace HotelManagement.Specs.Bookings;

// slice: view_booking_lookup. Which room each booking is for, so the Check-in Screen can fill it in
[BobcatFeature("View Booking Lookup")]
[BobcatSlice(SliceType = typeof(BookingLookup))]
public class view_booking_lookup(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model
    private readonly Guid bk002 = Guid.CreateVersion7(); // "bk-002" in the model

    [Fact]
    public async Task maps_a_booking_to_its_room()
    {
        await GivenEvents(TheHotel, Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101));

        await ThenReadModel<BookingLookup>(bk001, Specify<BookingLookup>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101));
    }

    [Fact]
    public async Task maps_each_booking_separately()
    {
        await GivenEvents(TheHotel,
            Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101),
            Specify<RoomBooked>().With(x => x.BookingId, bk002).With(x => x.RoomNumber, 102));

        await ThenDocuments<BookingLookup>(
            Specify<BookingLookup>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101),
            Specify<BookingLookup>().With(x => x.BookingId, bk002).With(x => x.RoomNumber, 102));
    }

    // ---- Beyond the board's examples -------------------------------------------------------------------------

    [Fact]
    public async Task the_check_in_screen_reads_the_room_for_a_booking()
    {
        await GivenEvents(TheHotel, Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101));

        var lookup = await WhenReading<BookingLookup>("/api/bookings/{bookingId}/room", bk001);

        ThenMatches(lookup, Specify<BookingLookup>().With(x => x.RoomNumber, 101));
    }

    [Fact]
    public async Task an_unknown_booking_is_not_found()
    {
        await WhenReading<BookingLookup>("/api/bookings/{bookingId}/room", bk001);

        ThenNotFound();
    }
}
