using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Stays;

// Howard Dierking's examples for 'check-in' (domain-source/slices/check-in.md), one specification each
[BobcatFeature("CheckIn")]
[BobcatSlice(SliceType = typeof(CheckIn))]
public class check_in_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Checks in a guest on the first day of their stay")]
    public async Task checks_in_a_guest_on_the_first_day_of_their_stay()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"));
        GivenTheDateIs(new DateOnly(2026, 9, 10));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101)), "/api/check-ins");

        ThenEvents(Specify<CheckedIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.GuestName, "Ada Lovelace")
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckOut, new DateOnly(2026, 9, 12)));
        ThenMessageSent<GuestCheckedInV1>();
    }

    [BobcatSpec(Name = "Checks in on a later night of the stay", Rule = "A guest checks in on a night of the stay")]
    public async Task checks_in_on_a_later_night_of_the_stay()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"));
        GivenTheDateIs(new DateOnly(2026, 9, 11));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101)), "/api/check-ins");

        ThenEvents(Specify<CheckedIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.GuestName, "Ada Lovelace")
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckOut, new DateOnly(2026, 9, 12)));
        ThenMessageSent<GuestCheckedInV1>();
    }

    [BobcatSpec(Name = "Refuses a booking that doesn't exist", Rule = "Only the booking's own email and room can check it in")]
    public async Task refuses_a_booking_that_doesn_t_exist()
    {
        await GivenHistory(GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"));
        GivenTheDateIs(new DateOnly(2026, 9, 10));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-404"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101)), "/api/check-ins");

        await ThenRefused("booking-not-found", "No booking matches that id and email");
    }

    [BobcatSpec(Name = "Refuses an email that isn't the booking's", Rule = "Only the booking's own email and room can check it in")]
    public async Task refuses_an_email_that_isn_t_the_booking_s()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"),
                GuestHistory.Registered(name: "Grace Hopper", email: "grace@example.com"));
        GivenTheDateIs(new DateOnly(2026, 9, 10));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("grace@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101)), "/api/check-ins");

        await ThenRefused("booking-not-found", "No booking matches that id and email");
    }

    [BobcatSpec(Name = "Refuses a second check-in", Rule = "A booking is checked in once")]
    public async Task refuses_a_second_check_in()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"),
                BookingHistory.CheckedIn(bookingId: "bk-001"));
        GivenTheDateIs(new DateOnly(2026, 9, 10));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101)), "/api/check-ins");

        await ThenRefused("already-checked-in", "This booking has already been checked in");
    }

    [BobcatSpec(Name = "Refuses a check-in before the stay begins", Rule = "A guest checks in on a night of the stay")]
    public async Task refuses_a_check_in_before_the_stay_begins()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"));
        GivenTheDateIs(new DateOnly(2026, 9, 9));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101)), "/api/check-ins");

        await ThenRefused("too-early-to-check-in", "Check-in opens on the first day of the stay");
    }

    [BobcatSpec(Name = "Refuses a check-in on the checkout day", Rule = "A guest checks in on a night of the stay")]
    public async Task refuses_a_check_in_on_the_checkout_day()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"));
        GivenTheDateIs(new DateOnly(2026, 9, 12));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101)), "/api/check-ins");

        await ThenRefused("stay-ended", "This stay has already ended");
    }

    [BobcatSpec(Name = "Refuses a room number that isn't the booking's", Rule = "Only the booking's own email and room can check it in")]
    public async Task refuses_a_room_number_that_isn_t_the_booking_s()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"));
        GivenTheDateIs(new DateOnly(2026, 9, 10));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(102)), "/api/check-ins");

        await ThenRefused("booking-not-found", "No booking matches that id and email");
    }

    [BobcatSpec(Name = "Refuses a room still being cleaned", Rule = "A room checked out since it was last readied is not ready")]
    public async Task refuses_a_room_still_being_cleaned()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-002", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 12), checkOut: new DateOnly(2026, 9, 14)),
                GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"),
                BookingHistory.CheckedOut(bookingId: "bk-001", roomNumber: 101));
        GivenTheDateIs(new DateOnly(2026, 9, 12));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-002"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101)), "/api/check-ins");

        await ThenRefused("room-not-ready", "This room is still being cleaned");
    }

    [BobcatSpec(Name = "Checks in once the room has been cleaned", Rule = "A room checked out since it was last readied is not ready")]
    public async Task checks_in_once_the_room_has_been_cleaned()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-002", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 12), checkOut: new DateOnly(2026, 9, 14)),
                GuestHistory.Registered(name: "Ada Lovelace", email: "ada@example.com"),
                BookingHistory.CheckedOut(bookingId: "bk-001", roomNumber: 101),
                RoomHistory.Readied(roomNumber: 101));
        GivenTheDateIs(new DateOnly(2026, 9, 12));

        await WhenPosted(Specify<CheckIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-002"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101)), "/api/check-ins");

        ThenEvents(Specify<CheckedIn>()
                    .With(x => x.BookingId, Ids.Booking("bk-002"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.GuestName, "Ada Lovelace")
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckOut, new DateOnly(2026, 9, 14)));
        ThenMessageSent<GuestCheckedInV1>();
    }
}
