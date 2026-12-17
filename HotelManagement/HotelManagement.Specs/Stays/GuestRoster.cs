using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Stays;

// Howard Dierking's examples for 'track-guest-presence' (domain-source/slices/track-guest-presence.md), one specification each
[BobcatFeature("GuestRoster")]
[BobcatSlice(SliceType = typeof(GuestRoster))]
public class guest_roster_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Lists a guest when they check in")]
    public async Task lists_a_guest_when_they_check_in()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", guestName: "Ada Lovelace", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12), checkedInAt: new DateTimeOffset(2026, 9, 10, 15, 0, 0, TimeSpan.Zero)));


        await ThenReadModel<GuestRoster>(Ids.Booking("bk-001").Value, Specify<GuestRoster>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.GuestName, "Ada Lovelace")
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckedInAt, new DateTimeOffset(2026, 9, 10, 15, 0, 0, TimeSpan.Zero))
                    .With(x => x.CheckOutBy, new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero))
                    .With(x => x.IsPresent, true));
    }

    [BobcatSpec(Name = "Marks a guest away when they leave")]
    public async Task marks_a_guest_away_when_they_leave()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Left(email: "ada@example.com"));


        await ThenReadModel<GuestRoster>(Ids.Booking("bk-001").Value, Specify<GuestRoster>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckOutBy, new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero))
                    .With(x => x.IsPresent, false));
    }

    [BobcatSpec(Name = "Marks a guest back when they return")]
    public async Task marks_a_guest_back_when_they_return()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Left(email: "ada@example.com"),
                GuestHistory.Arrived(email: "ada@example.com"));


        await ThenReadModel<GuestRoster>(Ids.Booking("bk-001").Value, Specify<GuestRoster>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckOutBy, new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero))
                    .With(x => x.IsPresent, true));
    }

    [BobcatSpec(Name = "Removes a booking once it is checked out", Rule = "A checked-out booking leaves the roster")]
    public async Task removes_a_booking_once_it_is_checked_out()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                BookingHistory.CheckedOut(bookingId: "bk-001", email: "ada@example.com"));


        await ThenNoReadModel<GuestRoster>();
    }

    [BobcatSpec(Name = "A guest's departure applies to each of their bookings", Rule = "Leaving and arriving apply to every row of the guest")]
    public async Task a_guest_s_departure_applies_to_each_of_their_bookings()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                BookingHistory.CheckedIn(bookingId: "bk-002", email: "ada@example.com", roomNumber: 102, checkOut: new DateOnly(2026, 9, 12)),
                GuestHistory.Left(email: "ada@example.com"));


        await ThenReadModel<GuestRoster>(Ids.Booking("bk-001").Value, Specify<GuestRoster>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckOutBy, new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero))
                    .With(x => x.IsPresent, false));
        await ThenReadModel<GuestRoster>(Ids.Booking("bk-002").Value, Specify<GuestRoster>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(102))
                    .With(x => x.CheckOutBy, new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero))
                    .With(x => x.IsPresent, false));
    }
}
