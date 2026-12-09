namespace HotelManagement.Specs.Stays;

// slice: hotel_proximity_translator. A guest's phone reports positions; only a change in whether a checked-in guest
// is at the hotel is recorded. The grounds: latitude 47.6200 to 47.6210, longitude -122.3500 to -122.3480
[BobcatFeature("Hotel Proximity Translator")]
[BobcatSlice(SliceName = "Hotel Proximity Translator")]
public class hotel_proximity_translator(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model
    private readonly Guid bk002 = Guid.CreateVersion7(); // "bk-002" in the model

    private const double InsideLatitude = 47.6205, InsideLongitude = -122.3490;
    private const double OutsideLatitude = 47.6300, OutsideLongitude = -122.3400;

    private Specified<CheckedIn> AdaCheckedIn(Guid booking) => Specify<CheckedIn>().With(x => x.BookingId, booking).With(x => x.Email, "ada@example.com");

    [Fact]
    public async Task records_a_checked_in_guest_leaving_the_hotel()
    {
        await GivenEvents(TheHotel, AdaCheckedIn(bk001));

        await WhenReceived(new PositionUpdated("ada@example.com", OutsideLatitude, OutsideLongitude, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));

        ThenEvents(new GuestLeftHotel("ada@example.com", new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task ignores_a_guest_already_away()
    {
        await GivenEvents(TheHotel, AdaCheckedIn(bk001), Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"));

        await WhenReceived(new PositionUpdated("ada@example.com", OutsideLatitude, OutsideLongitude, new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task records_a_guest_coming_back()
    {
        await GivenEvents(TheHotel, AdaCheckedIn(bk001), Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"));

        await WhenReceived(new PositionUpdated("ada@example.com", InsideLatitude, InsideLongitude, new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));

        ThenEvents(new GuestArrivedAtHotel("ada@example.com", new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task ignores_a_guest_already_at_the_hotel()
    {
        await GivenEvents(TheHotel, AdaCheckedIn(bk001));

        await WhenReceived(new PositionUpdated("ada@example.com", InsideLatitude, InsideLongitude, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task ignores_a_guest_who_isnt_checked_in()
    {
        await WhenReceived(new PositionUpdated("ada@example.com", OutsideLatitude, OutsideLongitude, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task ignores_a_guest_who_has_checked_out()
    {
        await GivenEvents(TheHotel,
            AdaCheckedIn(bk001),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.Email, "ada@example.com"));

        await WhenReceived(new PositionUpdated("ada@example.com", OutsideLatitude, OutsideLongitude, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task a_new_check_in_starts_the_guest_at_the_hotel()
    {
        await GivenEvents(TheHotel,
            AdaCheckedIn(bk001),
            Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.Email, "ada@example.com"),
            AdaCheckedIn(bk002));

        await WhenReceived(new PositionUpdated("ada@example.com", OutsideLatitude, OutsideLongitude, new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));

        ThenEvents(new GuestLeftHotel("ada@example.com", new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));
    }

    // ---- Beyond the board's examples -------------------------------------------------------------------------

    [Fact]
    public async Task the_edge_of_the_grounds_is_the_hotel()
    {
        await GivenEvents(TheHotel, AdaCheckedIn(bk001), Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"));

        await WhenReceived(new PositionUpdated("ada@example.com", 47.6210, -122.3500, new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));

        ThenEvents(Specify<GuestArrivedAtHotel>().With(x => x.Email, "ada@example.com"));
    }

    [Fact]
    public async Task a_guest_leaving_after_the_deadline_is_checked_out()
    {
        await GivenEvents(TheHotel,
            new CheckedIn(bk001, "ada@example.com", "Ada Lovelace", 101, new DateOnly(2026, 9, 12), new DateTimeOffset(2026, 9, 10, 15, 0, 0, TimeSpan.Zero)));
        GivenNow(new DateTimeOffset(2026, 9, 12, 14, 0, 0, TimeSpan.Zero));

        await WhenReceived(new PositionUpdated("ada@example.com", OutsideLatitude, OutsideLongitude, new DateTimeOffset(2026, 9, 12, 14, 0, 0, TimeSpan.Zero)));

        // Guest Left Hotel changes the roster row, the Check-out Automation looks at it, and it is past 11:00
        ThenEvents(Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"));
        ThenCaused(Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101));
    }
}
