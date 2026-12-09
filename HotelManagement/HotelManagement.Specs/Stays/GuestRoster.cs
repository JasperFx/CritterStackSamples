namespace HotelManagement.Specs.Stays;

// slice: track_guest_presence. One row per checked-in booking; the Check-out Automation's todo list
[BobcatFeature("Track Guest Presence")]
[BobcatSlice(SliceType = typeof(GuestRoster))]
public class track_guest_presence(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model
    private readonly Guid bk002 = Guid.CreateVersion7(); // "bk-002" in the model

    private Specified<CheckedIn> AdaCheckedIn(Guid booking, int room = 101)
        => Specify<CheckedIn>()
            .With(x => x.BookingId, booking)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.RoomNumber, room)
            .With(x => x.CheckOut, new DateOnly(2026, 9, 12));

    private static readonly DateTimeOffset TenOnTheTwelfth = new(2026, 9, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task lists_a_guest_when_they_check_in()
    {
        await GivenEvents(TheHotel, new CheckedIn(bk001, "ada@example.com", "Ada Lovelace", 101, new DateOnly(2026, 9, 12),
            new DateTimeOffset(2026, 9, 10, 15, 0, 0, TimeSpan.Zero)));

        await ThenReadModel<GuestRoster>(bk001, Specify<GuestRoster>()
            .With(x => x.BookingId, bk001)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.GuestName, "Ada Lovelace")
            .With(x => x.RoomNumber, 101)
            .With(x => x.CheckedInAt, new DateTimeOffset(2026, 9, 10, 15, 0, 0, TimeSpan.Zero))
            .With(x => x.CheckOutBy, TenOnTheTwelfth)
            .With(x => x.IsPresent, true));
    }

    [Fact]
    public async Task marks_a_guest_away_when_they_leave()
    {
        await GivenEvents(TheHotel, AdaCheckedIn(bk001), Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"));

        await ThenReadModel<GuestRoster>(bk001, Specify<GuestRoster>()
            .With(x => x.Email, "ada@example.com")
            .With(x => x.RoomNumber, 101)
            .With(x => x.CheckOutBy, TenOnTheTwelfth)
            .With(x => x.IsPresent, false));
    }

    [Fact]
    public async Task marks_a_guest_back_when_they_return()
    {
        await GivenEvents(TheHotel,
            AdaCheckedIn(bk001),
            Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"),
            Specify<GuestArrivedAtHotel>().With(x => x.Email, "ada@example.com"));

        await ThenReadModel<GuestRoster>(bk001, Specify<GuestRoster>()
            .With(x => x.Email, "ada@example.com")
            .With(x => x.RoomNumber, 101)
            .With(x => x.CheckOutBy, TenOnTheTwelfth)
            .With(x => x.IsPresent, true));
    }

    [Fact]
    public async Task removes_a_booking_once_it_is_checked_out()
    {
        await GivenEvents(TheHotel,
            AdaCheckedIn(bk001),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.Email, "ada@example.com"));

        await ThenNoReadModel<GuestRoster>();
    }

    [Fact]
    public async Task a_guests_departure_applies_to_each_of_their_bookings()
    {
        await GivenEvents(TheHotel,
            AdaCheckedIn(bk001, room: 101),
            AdaCheckedIn(bk002, room: 102),
            Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"));

        await ThenDocuments<GuestRoster>(
            Specify<GuestRoster>().With(x => x.BookingId, bk001).With(x => x.Email, "ada@example.com").With(x => x.RoomNumber, 101)
                .With(x => x.CheckOutBy, TenOnTheTwelfth).With(x => x.IsPresent, false),
            Specify<GuestRoster>().With(x => x.BookingId, bk002).With(x => x.Email, "ada@example.com").With(x => x.RoomNumber, 102)
                .With(x => x.CheckOutBy, TenOnTheTwelfth).With(x => x.IsPresent, false));
    }
}
