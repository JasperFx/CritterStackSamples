namespace HotelManagement.Specs.Stays;

// slice: check_out_automation, the automation half. The model gives a Guest Roster row; these specifications arrange
// the events the row is projected from, so the command the automation issues runs too
[BobcatFeature("Check-out Automation")]
[BobcatSlice(SliceName = "Check-out Automation")]
public class check_out_automation(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model

    // A roster row: bk-001, ada, checkOutBy 2026-09-12T10:00Z
    private CheckedIn AdaCheckedIn => new(bk001, "ada@example.com", "Ada Lovelace", 101, new DateOnly(2026, 9, 12),
        new DateTimeOffset(2026, 9, 10, 15, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task checks_out_a_guest_who_is_away_an_hour_after_checkout_time()
    {
        await GivenEvents(TheHotel, AdaCheckedIn, Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"));
        GivenNow(new DateTimeOffset(2026, 9, 12, 11, 0, 0, TimeSpan.Zero));

        await WhenReceived(new ReviewGuestRosterRow(bk001));

        ThenMessageSent(new CheckOutDepartedGuest(bk001, "ada@example.com"));
        ThenCaused(Specify<CheckedOut>().With(x => x.BookingId, bk001));
    }

    [Fact]
    public async Task leaves_a_guest_who_is_still_at_the_hotel()
    {
        await GivenEvents(TheHotel, AdaCheckedIn);
        GivenNow(new DateTimeOffset(2026, 9, 12, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(new ReviewGuestRosterRow(bk001));

        ThenTheActSucceeded();
        ThenNoMessageSent<CheckOutDepartedGuest>();
    }

    [Fact]
    public async Task leaves_an_away_guest_until_an_hour_after_checkout_time()
    {
        await GivenEvents(TheHotel, AdaCheckedIn, Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com"));
        GivenNow(new DateTimeOffset(2026, 9, 12, 10, 59, 0, TimeSpan.Zero));

        await WhenReceived(new ReviewGuestRosterRow(bk001));

        ThenTheActSucceeded();
        ThenNoMessageSent<CheckOutDepartedGuest>();
    }
}

// slice: check_out_automation, the command half. Decides from the events, not the roster: the guest may have come
// back since the roster was read
[BobcatFeature("Check Out Departed Guest")]
[BobcatSlice(SliceType = typeof(CheckOutDepartedGuest))]
public class check_out_departed_guest(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model

    private Specified<CheckedIn> AdaCheckedIn => Specify<CheckedIn>()
        .With(x => x.BookingId, bk001)
        .With(x => x.Email, "ada@example.com")
        .With(x => x.RoomNumber, 101)
        .With(x => x.CheckOut, new DateOnly(2026, 9, 12));

    private static Specified<GuestLeftHotel> AdaLeft => Specify<GuestLeftHotel>().With(x => x.Email, "ada@example.com");

    [Fact]
    public async Task checks_out_a_departed_guest()
    {
        await GivenEvents(TheHotel, AdaCheckedIn, AdaLeft);
        GivenNow(new DateTimeOffset(2026, 9, 12, 11, 0, 0, TimeSpan.Zero));

        await WhenReceived(new CheckOutDepartedGuest(bk001, "ada@example.com"));

        ThenEvents(new CheckedOut(bk001, 101, "ada@example.com", new DateOnly(2026, 9, 12), new DateTimeOffset(2026, 9, 12, 11, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task does_nothing_when_the_guest_has_come_back()
    {
        await GivenEvents(TheHotel, AdaCheckedIn, AdaLeft, Specify<GuestArrivedAtHotel>().With(x => x.Email, "ada@example.com"));
        GivenNow(new DateTimeOffset(2026, 9, 12, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(new CheckOutDepartedGuest(bk001, "ada@example.com"));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task does_nothing_before_the_deadline()
    {
        await GivenEvents(TheHotel, AdaCheckedIn, AdaLeft);
        GivenNow(new DateTimeOffset(2026, 9, 12, 10, 59, 0, TimeSpan.Zero));

        await WhenReceived(new CheckOutDepartedGuest(bk001, "ada@example.com"));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task does_nothing_for_a_guest_away_before_the_last_day()
    {
        await GivenEvents(TheHotel, AdaCheckedIn, AdaLeft);
        GivenNow(new DateTimeOffset(2026, 9, 11, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(new CheckOutDepartedGuest(bk001, "ada@example.com"));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task does_nothing_for_a_booking_already_checked_out()
    {
        await GivenEvents(TheHotel,
            AdaCheckedIn,
            AdaLeft,
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.Email, "ada@example.com"));
        GivenNow(new DateTimeOffset(2026, 9, 12, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(new CheckOutDepartedGuest(bk001, "ada@example.com"));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_booking_that_was_never_checked_in()
    {
        GivenNow(new DateTimeOffset(2026, 9, 12, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(new CheckOutDepartedGuest(bk001, "ada@example.com"));

        ThenRefusedWith("This booking has not been checked in");
        ThenNoEvents();
    }
}
