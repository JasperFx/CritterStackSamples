using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Folios;

// Howard Dierking's examples for 'settle-folio' (domain-source/slices/settle-folio.md), one specification each
[BobcatFeature("FolioSettler")]
[BobcatSlice(SliceName = "FolioSettler")]
public class folio_settler_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Settles a folio that has been checked out")]
    public async Task settles_a_folio_that_has_been_checked_out()
    {
        await GivenReadModel(new Folio { Id = Ids.Booking("bk-001").Value, Status = "Checked out" });

        await WhenReceived(BookingHistory.CheckedOut(bookingId: "bk-001"));

        ThenMessageSent(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));
    }

    [BobcatSpec(Name = "Leaves a folio that is already settled", Rule = "A folio is settled once: settled or failed, it is left alone")]
    public async Task leaves_a_folio_that_is_already_settled()
    {
        await GivenReadModel(new Folio { Id = Ids.Booking("bk-001").Value, Status = "Settled" });

        await WhenReceived(BookingHistory.CheckedOut(bookingId: "bk-001"));

        ThenTheActSucceeded();
        ThenNoMessageSent<SettleFolio>();
    }

    [BobcatSpec(Name = "Leaves a folio whose settlement failed", Rule = "A folio is settled once: settled or failed, it is left alone")]
    public async Task leaves_a_folio_whose_settlement_failed()
    {
        await GivenReadModel(new Folio { Id = Ids.Booking("bk-001").Value, Status = "Settlement failed" });

        await WhenReceived(BookingHistory.CheckedOut(bookingId: "bk-001"));

        ThenTheActSucceeded();
        ThenNoMessageSent<SettleFolio>();
    }

    [BobcatSpec(Name = "Captures the hold and charges the rest", Rule = "Capture the smaller of hold and charges, then charge any remainder")]
    public async Task captures_the_hold_and_charges_the_rest()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)));
        GivenTheCaptureIsApproved();
        GivenTheChargeIsApproved();

        await WhenReceived(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));

        ThenEvents(Specify<FolioSettled>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.NightsCharged, 2)
                    .With(x => x.TotalCharges, 360.00m)
                    .With(x => x.CapturedAmount, 270.00m)
                    .With(x => x.ChargedAmount, 90.00m)
                    .With(x => x.ReleasedAmount, 0.00m));
        ThenMessageSent<FolioSettledV1>();
    }

    [BobcatSpec(Name = "Charges only the nights stayed after an early checkout", Rule = "Nights charged run from check-in to the checkout day, at least 1 and at most the nights booked")]
    public async Task charges_only_the_nights_stayed_after_an_early_checkout()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 14), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 720.00m, holdAmount: 540.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero)));
        GivenTheCaptureIsApproved();

        await WhenReceived(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));

        ThenEvents(Specify<FolioSettled>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.NightsCharged, 1)
                    .With(x => x.TotalCharges, 180.00m)
                    .With(x => x.CapturedAmount, 180.00m)
                    .With(x => x.ChargedAmount, 0.00m)
                    .With(x => x.ReleasedAmount, 360.00m));
        ThenMessageSent<FolioSettledV1>();
    }

    [BobcatSpec(Name = "Charges one night for a same-day checkout", Rule = "Nights charged run from check-in to the checkout day, at least 1 and at most the nights booked")]
    public async Task charges_one_night_for_a_same_day_checkout()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 10, 22, 0, 0, TimeSpan.Zero)));
        GivenTheCaptureIsApproved();

        await WhenReceived(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));

        ThenEvents(Specify<FolioSettled>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.NightsCharged, 1)
                    .With(x => x.TotalCharges, 180.00m)
                    .With(x => x.CapturedAmount, 180.00m)
                    .With(x => x.ChargedAmount, 0.00m)
                    .With(x => x.ReleasedAmount, 90.00m));
        ThenMessageSent<FolioSettledV1>();
    }

    [BobcatSpec(Name = "Charges no more than the nights booked", Rule = "Nights charged run from check-in to the checkout day, at least 1 and at most the nights booked")]
    public async Task charges_no_more_than_the_nights_booked()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 13, 11, 0, 0, TimeSpan.Zero)));
        GivenTheCaptureIsApproved();
        GivenTheChargeIsApproved();

        await WhenReceived(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));

        ThenEvents(Specify<FolioSettled>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.NightsCharged, 2)
                    .With(x => x.TotalCharges, 360.00m)
                    .With(x => x.CapturedAmount, 270.00m)
                    .With(x => x.ChargedAmount, 90.00m)
                    .With(x => x.ReleasedAmount, 0.00m));
        ThenMessageSent<FolioSettledV1>();
    }

    [BobcatSpec(Name = "Records a failed capture", Rule = "A decline records the failure with what was captured before it")]
    public async Task records_a_failed_capture()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)));
        GivenTheCaptureIsDeclined("Authorization expired");

        await WhenReceived(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));

        ThenEvents(Specify<FolioSettlementFailed>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.CapturedAmount, 0.00m)
                    .With(x => x.Reason, "Authorization expired"));
    }

    [BobcatSpec(Name = "Records a declined charge after the hold was captured", Rule = "A decline records the failure with what was captured before it")]
    public async Task records_a_declined_charge_after_the_hold_was_captured()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)));
        GivenTheCaptureIsApproved();
        GivenTheChargeIsDeclined("Card declined");

        await WhenReceived(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));

        ThenEvents(Specify<FolioSettlementFailed>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.CapturedAmount, 270.00m)
                    .With(x => x.Reason, "Card declined"));
    }

    [BobcatSpec(Name = "Does nothing for a folio already settled", Rule = "A folio is settled once: settled or failed, it is left alone")]
    public async Task does_nothing_for_a_folio_already_settled()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)),
                BookingHistory.Settled(bookingId: "bk-001", nightsCharged: 2, totalCharges: 360.00m, capturedAmount: 270.00m, chargedAmount: 90.00m, releasedAmount: 0.00m));

        await WhenReceived(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));

        ThenTheActSucceeded();
        ThenNoEvents();
        ThenThePaymentGatewayIsNeverAsked();
    }

    [BobcatSpec(Name = "Does nothing after a failed settlement", Rule = "A folio is settled once: settled or failed, it is left alone")]
    public async Task does_nothing_after_a_failed_settlement()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"),
                BookingHistory.CheckedOut(bookingId: "bk-001", checkedOutAt: new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)),
                BookingHistory.SettlementFailed(bookingId: "bk-001", capturedAmount: 0.00m, reason: "Authorization expired"));

        await WhenReceived(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));

        ThenTheActSucceeded();
        ThenNoEvents();
        ThenThePaymentGatewayIsNeverAsked();
    }

    [BobcatSpec(Name = "Refuses a booking that hasn't been checked out", Rule = "Only a checked-out booking is settled")]
    public async Task refuses_a_booking_that_hasn_t_been_checked_out()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com", checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12), cardToken: "tok-visa-4242", nightlyRate: 180.00m, totalCost: 360.00m, holdAmount: 270.00m, authorizationId: "auth-001"));

        await WhenReceived(Specify<SettleFolio>()
                    .With(x => x.BookingId, Ids.Booking("bk-001")));

        // Only an automation issues SettleFolio: "This booking has not been checked out" records nothing rather than failing
        ThenTheActSucceeded();
        ThenNoEvents();
        ThenThePaymentGatewayIsNeverAsked();
    }
}
