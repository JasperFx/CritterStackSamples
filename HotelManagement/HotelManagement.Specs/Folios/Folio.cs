using static HotelManagement.Specs.Folios.FolioHistory;

namespace HotelManagement.Specs.Folios;

// slice: track_folio. A booking's account, and the todo list of the Folio Settler and the Folio Mailer
[BobcatFeature("Track Folio")]
[BobcatSlice(SliceType = typeof(Folio))]
public class track_folio(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model

    [Fact]
    public async Task opens_a_folio_at_the_price_of_the_booking()
    {
        await GivenEvents(TheHotel, TwoNights(bk001));

        await ThenReadModel<Folio>(bk001, Specify<Folio>()
            .With(x => x.BookingId, bk001)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.RoomNumber, 101)
            .With(x => x.NightlyRate, 180.00m)
            .With(x => x.NightsCharged, 2)
            .With(x => x.TotalCharges, 360.00m)
            .With(x => x.HoldAmount, 270.00m)
            .With(x => x.Status, "Booked"));
    }

    [Fact]
    public async Task records_the_guests_name_at_check_in()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedIn(bk001));

        await ThenReadModel<Folio>(bk001, Specify<Folio>()
            .With(x => x.GuestName, "Ada Lovelace")
            .With(x => x.Status, "Checked in"));
    }

    [Fact]
    public async Task is_due_for_settlement_once_the_guest_checks_out()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedIn(bk001), FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth));

        await ThenReadModel<Folio>(bk001, Specify<Folio>().With(x => x.Status, "Checked out"));
    }

    [Fact]
    public async Task shows_the_settled_charges()
    {
        await GivenEvents(TheHotel,
            Booked(bk001, new DateOnly(2026, 9, 14), 720.00m, 540.00m),
            FolioHistory.CheckedIn(bk001),
            FolioHistory.CheckedOut(bk001, new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero), new DateOnly(2026, 9, 14)),
            Specify<FolioSettled>().With(x => x.BookingId, bk001).With(x => x.NightsCharged, 1).With(x => x.TotalCharges, 180.00m)
                .With(x => x.CapturedAmount, 180.00m).With(x => x.ChargedAmount, 0.00m).With(x => x.ReleasedAmount, 360.00m));

        await ThenReadModel<Folio>(bk001, Specify<Folio>()
            .With(x => x.NightsCharged, 1)
            .With(x => x.TotalCharges, 180.00m)
            .With(x => x.CapturedAmount, 180.00m)
            .With(x => x.ChargedAmount, 0.00m)
            .With(x => x.Status, "Settled"));
    }

    [Fact]
    public async Task flags_a_failed_settlement()
    {
        await GivenEvents(TheHotel,
            TwoNights(bk001),
            FolioHistory.CheckedIn(bk001),
            FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth),
            Specify<FolioSettlementFailed>().With(x => x.BookingId, bk001).With(x => x.CapturedAmount, 270.00m).With(x => x.Reason, "Card declined"));

        await ThenReadModel<Folio>(bk001, Specify<Folio>().With(x => x.Status, "Settlement failed"));
    }

    [Fact]
    public async Task shows_that_the_folio_was_sent()
    {
        await GivenEvents(TheHotel,
            TwoNights(bk001),
            FolioHistory.CheckedIn(bk001),
            FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth),
            Specify<FolioSettled>().With(x => x.BookingId, bk001).With(x => x.NightsCharged, 2).With(x => x.TotalCharges, 360.00m)
                .With(x => x.CapturedAmount, 270.00m).With(x => x.ChargedAmount, 90.00m),
            Specify<FolioSent>().With(x => x.BookingId, bk001).With(x => x.Email, "ada@example.com"));

        await ThenReadModel<Folio>(bk001, Specify<Folio>().With(x => x.Status, "Sent"));
    }
}
