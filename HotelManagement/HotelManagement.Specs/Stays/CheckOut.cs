using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Stays;

// Howard Dierking's examples for 'check-out' (domain-source/slices/check-out.md), one specification each
[BobcatFeature("CheckOut")]
[BobcatSlice(SliceType = typeof(CheckOut))]
public class check_out_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Checks out a guest on their check-out day")]
    public async Task checks_out_a_guest_on_their_check_out_day()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero));

        await WhenPosted(Specify<CheckOut>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")), "/api/check-outs");

        ThenEvents(Specify<CheckedOut>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.CheckOut, new DateOnly(2026, 9, 12))
                    .With(x => x.CheckedOutAt, new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)));
        ThenMessageSent<GuestCheckedOutV1>();
    }

    [BobcatSpec(Name = "Checks out a guest before their stay ends", Rule = "A guest may check out at any time during the stay")]
    public async Task checks_out_a_guest_before_their_stay_ends()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 14)),
                BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 14)));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero));

        await WhenPosted(Specify<CheckOut>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")), "/api/check-outs");

        ThenEvents(Specify<CheckedOut>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.CheckOut, new DateOnly(2026, 9, 14))
                    .With(x => x.CheckedOutAt, new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero)));
        ThenMessageSent<GuestCheckedOutV1>();
    }

    [BobcatSpec(Name = "Refuses a booking that doesn't exist", Rule = "Only the booking's own email can check it out")]
    public async Task refuses_a_booking_that_doesn_t_exist()
    {
        await WhenPosted(Specify<CheckOut>()
                    .With(x => x.BookingId, Ids.Booking("bk-404"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")), "/api/check-outs");

        await ThenRefused("booking-not-found", "No booking matches that id and email");
    }

    [BobcatSpec(Name = "Refuses an email that isn't the booking's", Rule = "Only the booking's own email can check it out")]
    public async Task refuses_an_email_that_isn_t_the_booking_s()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)));

        await WhenPosted(Specify<CheckOut>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("grace@example.com")), "/api/check-outs");

        await ThenRefused("booking-not-found", "No booking matches that id and email");
    }

    [BobcatSpec(Name = "Refuses a booking that hasn't been checked in", Rule = "Only a checked-in booking is checked out, once")]
    public async Task refuses_a_booking_that_hasn_t_been_checked_in()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)));

        await WhenPosted(Specify<CheckOut>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")), "/api/check-outs");

        await ThenRefused("not-checked-in", "This booking has not been checked in");
    }

    [BobcatSpec(Name = "Refuses a booking already checked out", Rule = "Only a checked-in booking is checked out, once")]
    public async Task refuses_a_booking_already_checked_out()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                BookingHistory.CheckedOut(bookingId: "bk-001", email: "ada@example.com"));

        await WhenPosted(Specify<CheckOut>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com")), "/api/check-outs");

        await ThenRefused("already-checked-out", "This booking has already been checked out");
    }
}
