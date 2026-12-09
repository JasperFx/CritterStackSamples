using static HotelManagement.Specs.Folios.FolioHistory;

namespace HotelManagement.Specs.Folios;

// slice: settle_folio, the automation half. The model gives a Folio row; these specifications arrange the events it
// is projected from, so the Settle Folio the settler issues runs too
[BobcatFeature("Folio Settler")]
[BobcatSlice(SliceName = "Folio Settler")]
public class folio_settler(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model

    [Fact]
    public async Task settles_a_folio_that_has_been_checked_out()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedIn(bk001), FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth));

        await WhenReceived(new ReviewFolioForSettlement(bk001));

        ThenMessageSent(new SettleFolio(bk001));
        ThenCaused(Specify<FolioSettled>().With(x => x.BookingId, bk001));
    }

    [Fact]
    public async Task leaves_a_folio_that_is_already_settled()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedIn(bk001), FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth),
            Specify<FolioSettled>().With(x => x.BookingId, bk001));

        await WhenReceived(new ReviewFolioForSettlement(bk001));

        ThenTheActSucceeded();
        ThenNoMessageSent<SettleFolio>();
    }

    [Fact]
    public async Task leaves_a_folio_whose_settlement_failed()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedIn(bk001), FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth),
            Specify<FolioSettlementFailed>().With(x => x.BookingId, bk001));

        await WhenReceived(new ReviewFolioForSettlement(bk001));

        ThenTheActSucceeded();
        ThenNoMessageSent<SettleFolio>();
    }
}

// slice: settle_folio, the command half. Capture the hold for the smaller of the hold and the charges, then charge
// any remainder. Not retried on a decline: staff follow up
[BobcatFeature("Settle Folio")]
[BobcatSlice(SliceType = typeof(SettleFolio))]
public class settle_folio(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model

    [Fact]
    public async Task captures_the_hold_and_charges_the_rest()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth));
        GivenThePaymentGatewayApprovesTheCapture();
        GivenThePaymentGatewayApprovesTheCharge();

        await WhenReceived(new SettleFolio(bk001));

        // settledAt is assigned by the system, so it is not compared
        ThenEvents(Specify<FolioSettled>()
            .With(x => x.BookingId, bk001)
            .With(x => x.NightsCharged, 2)
            .With(x => x.TotalCharges, 360.00m)
            .With(x => x.CapturedAmount, 270.00m)
            .With(x => x.ChargedAmount, 90.00m)
            .With(x => x.ReleasedAmount, 0.00m));
        ThenTheHoldWasCaptured(270.00m, "auth-001");
        ThenTheCardWasCharged(90.00m, "tok-visa-4242");
    }

    [Fact]
    public async Task charges_only_the_nights_stayed_after_an_early_checkout()
    {
        await GivenEvents(TheHotel,
            Booked(bk001, new DateOnly(2026, 9, 14), 720.00m, 540.00m),
            FolioHistory.CheckedOut(bk001, new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero), new DateOnly(2026, 9, 14)));
        GivenThePaymentGatewayApprovesTheCapture();

        await WhenReceived(new SettleFolio(bk001));

        ThenEvents(Specify<FolioSettled>()
            .With(x => x.BookingId, bk001)
            .With(x => x.NightsCharged, 1)
            .With(x => x.TotalCharges, 180.00m)
            .With(x => x.CapturedAmount, 180.00m)
            .With(x => x.ChargedAmount, 0.00m)
            .With(x => x.ReleasedAmount, 360.00m));
        ThenNothingWasCharged();
    }

    [Fact]
    public async Task charges_one_night_for_a_same_day_checkout()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedOut(bk001, new DateTimeOffset(2026, 9, 10, 22, 0, 0, TimeSpan.Zero)));
        GivenThePaymentGatewayApprovesTheCapture();

        await WhenReceived(new SettleFolio(bk001));

        ThenEvents(Specify<FolioSettled>()
            .With(x => x.BookingId, bk001)
            .With(x => x.NightsCharged, 1)
            .With(x => x.TotalCharges, 180.00m)
            .With(x => x.CapturedAmount, 180.00m)
            .With(x => x.ChargedAmount, 0.00m)
            .With(x => x.ReleasedAmount, 90.00m));
    }

    [Fact]
    public async Task charges_no_more_than_the_nights_booked()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedOut(bk001, new DateTimeOffset(2026, 9, 13, 11, 0, 0, TimeSpan.Zero)));
        GivenThePaymentGatewayApprovesTheCapture();
        GivenThePaymentGatewayApprovesTheCharge();

        await WhenReceived(new SettleFolio(bk001));

        ThenEvents(Specify<FolioSettled>()
            .With(x => x.BookingId, bk001)
            .With(x => x.NightsCharged, 2)
            .With(x => x.TotalCharges, 360.00m)
            .With(x => x.CapturedAmount, 270.00m)
            .With(x => x.ChargedAmount, 90.00m)
            .With(x => x.ReleasedAmount, 0.00m));
    }

    [Fact]
    public async Task records_a_failed_capture()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth));
        GivenThePaymentGatewayDeclinesTheCapture("Authorization expired");

        await WhenReceived(new SettleFolio(bk001));

        ThenEvents(Specify<FolioSettlementFailed>()
            .With(x => x.BookingId, bk001)
            .With(x => x.CapturedAmount, 0.00m)
            .With(x => x.Reason, "Authorization expired"));
        ThenNothingWasCharged();
    }

    [Fact]
    public async Task records_a_declined_charge_after_the_hold_was_captured()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth));
        GivenThePaymentGatewayApprovesTheCapture();
        GivenThePaymentGatewayDeclinesTheCharge("Card declined");

        await WhenReceived(new SettleFolio(bk001));

        ThenEvents(Specify<FolioSettlementFailed>()
            .With(x => x.BookingId, bk001)
            .With(x => x.CapturedAmount, 270.00m)
            .With(x => x.Reason, "Card declined"));
    }

    [Fact]
    public async Task does_nothing_for_a_folio_already_settled()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth),
            new FolioSettled(bk001, 2, 360.00m, 270.00m, 90.00m, 0.00m, QuarterPastNineOnTheTwelfth));

        await WhenReceived(new SettleFolio(bk001));

        ThenTheActSucceeded();
        ThenNoEvents();
        ThenNothingWasSettled();
    }

    [Fact]
    public async Task does_nothing_after_a_failed_settlement()
    {
        await GivenEvents(TheHotel, TwoNights(bk001), FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth),
            new FolioSettlementFailed(bk001, 0.00m, "Authorization expired", QuarterPastNineOnTheTwelfth));

        await WhenReceived(new SettleFolio(bk001));

        ThenTheActSucceeded();
        ThenNoEvents();
        ThenNothingWasSettled();
    }

    [Fact]
    public async Task refuses_a_booking_that_hasnt_been_checked_out()
    {
        await GivenEvents(TheHotel, TwoNights(bk001));

        await WhenReceived(new SettleFolio(bk001));

        ThenRefusedWith("This booking has not been checked out");
        ThenNoEvents();
        ThenNothingWasSettled();
    }
}
