using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Folios;

// Howard Dierking's examples for 'track-folio' (domain-source/slices/track-folio.md), one specification each
[BobcatFeature("Folio")]
[BobcatSlice(SliceType = typeof(Folio))]
public class folio_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Opens a folio at the price of the booking")]
    public async Task opens_a_folio_at_the_price_of_the_booking()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"));


        await ThenReadModel<Folio>(Ids.Booking("bk-001").Value, Specify<Folio>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.NightlyRate, 180.00m)
                    .With(x => x.NightsCharged, 2)
                    .With(x => x.TotalCharges, 360.00m)
                    .With(x => x.HoldAmount, 270.00m)
                    .With(x => x.Status, "Booked"));
    }

    [BobcatSpec(Name = "Records the guest's name at check-in")]
    public async Task records_the_guest_s_name_at_check_in()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", guestName: "Ada Lovelace"));


        await ThenReadModel<Folio>(Ids.Booking("bk-001").Value, Specify<Folio>()
                    .With(x => x.GuestName, "Ada Lovelace")
                    .With(x => x.Status, "Checked in"));
    }

    [BobcatSpec(Name = "Is due for settlement once the guest checks out")]
    public async Task is_due_for_settlement_once_the_guest_checks_out()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", guestName: "Ada Lovelace"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)));


        await ThenReadModel<Folio>(Ids.Booking("bk-001").Value, Specify<Folio>()
                    .With(x => x.Status, "Checked out"));
    }

    [BobcatSpec(Name = "Shows the settled charges")]
    public async Task shows_the_settled_charges()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 14), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 720.00m, holdAmount: 540.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", guestName: "Ada Lovelace"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero)),
                BookingHistory.Settled(bookingId: "bk-001", nightsCharged: 1, totalCharges: 180.00m, capturedAmount: 180.00m, chargedAmount: 0.00m, releasedAmount: 360.00m));


        await ThenReadModel<Folio>(Ids.Booking("bk-001").Value, Specify<Folio>()
                    .With(x => x.NightsCharged, 1)
                    .With(x => x.TotalCharges, 180.00m)
                    .With(x => x.CapturedAmount, 180.00m)
                    .With(x => x.ChargedAmount, 0.00m)
                    .With(x => x.Status, "Settled"));
    }

    [BobcatSpec(Name = "Flags a failed settlement")]
    public async Task flags_a_failed_settlement()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", guestName: "Ada Lovelace"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)),
                BookingHistory.SettlementFailed(bookingId: "bk-001", capturedAmount: 270.00m, reason: "Card declined"));


        await ThenReadModel<Folio>(Ids.Booking("bk-001").Value, Specify<Folio>()
                    .With(x => x.Status, "Settlement failed"));
    }

    [BobcatSpec(Name = "Shows that the folio was sent")]
    public async Task shows_that_the_folio_was_sent()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", guestName: "Ada Lovelace"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)),
                BookingHistory.Settled(bookingId: "bk-001", nightsCharged: 2, totalCharges: 360.00m, capturedAmount: 270.00m, chargedAmount: 90.00m, releasedAmount: 0.00m),
                BookingHistory.Sent(bookingId: "bk-001", email: "ada@example.com"));


        await ThenReadModel<Folio>(Ids.Booking("bk-001").Value, Specify<Folio>()
                    .With(x => x.Status, "Sent"));
    }
}
