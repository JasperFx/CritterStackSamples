using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Stays;

// Howard Dierking's examples for 'check-out-automation' (domain-source/slices/check-out-automation.md), one specification each
[BobcatFeature("CheckOutAutomation")]
[BobcatSlice(SliceName = "CheckOutAutomation")]
public class check_out_automation_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Checks out a guest who is away an hour after checkout time", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task checks_out_a_guest_who_is_away_an_hour_after_checkout_time()
    {
        await GivenReadModel(new GuestRoster { Id = Ids.Booking("bk-001").Value, Email = new GuestEmail("ada@example.com"), CheckOutBy = new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero), IsPresent = false });
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 11, 0, 0, TimeSpan.Zero));

        await WhenReceived(GuestHistory.Left(email: "ada@example.com"));

        ThenMessageSent(Specify<CheckOutDepartedGuest>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")));
    }

    [BobcatSpec(Name = "Leaves a guest who is still at the hotel", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task leaves_a_guest_who_is_still_at_the_hotel()
    {
        await GivenReadModel(new GuestRoster { Id = Ids.Booking("bk-001").Value, Email = new GuestEmail("ada@example.com"), CheckOutBy = new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero), IsPresent = true });
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(GuestHistory.Left(email: "ada@example.com"));

        ThenTheActSucceeded();
        ThenNoMessageSent<CheckOutDepartedGuest>();
    }

    [BobcatSpec(Name = "Leaves an away guest until an hour after checkout time", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task leaves_an_away_guest_until_an_hour_after_checkout_time()
    {
        await GivenReadModel(new GuestRoster { Id = Ids.Booking("bk-001").Value, Email = new GuestEmail("ada@example.com"), CheckOutBy = new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero), IsPresent = false });
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 10, 59, 0, TimeSpan.Zero));

        await WhenReceived(GuestHistory.Left(email: "ada@example.com"));

        ThenTheActSucceeded();
        ThenNoMessageSent<CheckOutDepartedGuest>();
    }

    [BobcatSpec(Name = "Checks out a departed guest", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task checks_out_a_departed_guest()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Left(email: "ada@example.com"));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 11, 0, 0, TimeSpan.Zero));

        await WhenReceived(Specify<CheckOutDepartedGuest>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")));

        ThenEvents(Specify<CheckedOut>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.CheckOut, new DateOnly(2026, 9, 12))
                    .With(x => x.CheckedOutAt, new DateTimeOffset(2026, 9, 12, 11, 0, 0, TimeSpan.Zero)));
        ThenMessageSent<GuestCheckedOutV1>();
    }

    [BobcatSpec(Name = "Does nothing when the guest has come back", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task does_nothing_when_the_guest_has_come_back()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Left(email: "ada@example.com"),
                GuestHistory.Arrived(email: "ada@example.com"));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(Specify<CheckOutDepartedGuest>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Does nothing before the deadline", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task does_nothing_before_the_deadline()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Left(email: "ada@example.com"));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 10, 59, 0, TimeSpan.Zero));

        await WhenReceived(Specify<CheckOutDepartedGuest>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Does nothing for a guest away before the last day", Rule = "A guest away an hour after checkout time is checked out")]
    public async Task does_nothing_for_a_guest_away_before_the_last_day()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Left(email: "ada@example.com"));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 11, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(Specify<CheckOutDepartedGuest>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Does nothing for a booking already checked out", Rule = "A booking is checked out once")]
    public async Task does_nothing_for_a_booking_already_checked_out()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Left(email: "ada@example.com"),
                BookingHistory.CheckedOut(bookingId: "bk-001", email: "ada@example.com"));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(Specify<CheckOutDepartedGuest>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Refuses a booking that was never checked in", Rule = "Only a checked-in booking is checked out")]
    public async Task refuses_a_booking_that_was_never_checked_in()
    {
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 11, 30, 0, TimeSpan.Zero));

        await WhenReceived(Specify<CheckOutDepartedGuest>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")));

        // Only an automation issues CheckOutDepartedGuest: "This booking has not been checked in" records nothing rather than failing
        ThenTheActSucceeded();
        ThenNoEvents();
    }
}
