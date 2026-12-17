using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Stays;

// Jeremy, round 3: a timer per stay. What the model's examples state as "the automation looks at a row", end to end
[BobcatFeature("CheckOutAutomation")]
[BobcatSlice(SliceName = "CheckOutAutomation")]
public class check_out_timer_edge_cases(AppFixture app) : HotelManagementHttpSpec(app)
{
    private async Task AdaCheckedInToday()
    {
        await GivenHistory(
            BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com",
                checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
            GuestHistory.Registered(email: "ada@example.com"));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 10, 15, 0, 0, TimeSpan.Zero));
    }

    [BobcatSpec(Name = "Checking in sets the checkout look for an hour after checkout time", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task checking_in_sets_the_checkout_look_for_an_hour_after_checkout_time()
    {
        await AdaCheckedInToday();

        await WhenPosted(new CheckIn(Ids.Booking("bk-001"), new GuestEmail("ada@example.com"), new RoomNumber(101)), "/api/check-ins");

        ThenMessageScheduled(new CheckOutDepartedGuest(Ids.Booking("bk-001"), new GuestEmail("ada@example.com")));
    }

    [BobcatSpec(Name = "A guest who left before checkout time is checked out when the look comes due", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task a_guest_who_left_before_checkout_time_is_checked_out_when_the_look_comes_due()
    {
        await GivenHistory(
            BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com",
                checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
            BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
            GuestHistory.Left(email: "ada@example.com", departedAt: new DateTimeOffset(2026, 9, 12, 9, 0, 0, TimeSpan.Zero)));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 11, 0, 0, TimeSpan.Zero));

        await WhenReceived(new CheckOutDepartedGuest(Ids.Booking("bk-001"), new GuestEmail("ada@example.com")));

        ThenEvents(Specify<CheckedOut>()
            .With(x => x.BookingId, Ids.Booking("bk-001"))
            .With(x => x.CheckedOutAt, new DateTimeOffset(2026, 9, 12, 11, 0, 0, TimeSpan.Zero)));
        ThenMessageSent<GuestCheckedOutV1>();
    }

    [BobcatSpec(Name = "A guest who walks out after the deadline is checked out as they leave", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task a_guest_who_walks_out_after_the_deadline_is_checked_out_as_they_leave()
    {
        await GivenHistory(
            BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com",
                checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
            BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 14, 0, 0, TimeSpan.Zero));

        // Her phone sees her outside the grounds: the translator records it, the roster marks her away, the automation
        // looks, and the command checks her out
        await WhenReceived(new PositionUpdated(new GuestEmail("ada@example.com"), 47.6300, -122.3400, new DateTimeOffset(2026, 9, 12, 14, 0, 0, TimeSpan.Zero)));

        ThenEvents(Specify<GuestLeftHotel>());
        ThenCaused<CheckedOut>();
    }
}
