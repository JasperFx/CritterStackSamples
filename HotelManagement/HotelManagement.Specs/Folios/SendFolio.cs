using static HotelManagement.Specs.Folios.FolioHistory;

namespace HotelManagement.Specs.Folios;

// slice: send_folio, the automation half. The model gives a Folio row; these specifications arrange the events it is
// projected from. The mailer sends before it records, with the booking as the email's idempotency key
[BobcatFeature("Folio Mailer")]
[BobcatSlice(SliceName = "Folio Mailer")]
public class folio_mailer(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model

    private object[] SettledHistory =>
    [
        TwoNights(bk001),
        FolioHistory.CheckedIn(bk001),
        FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth),
        new FolioSettled(bk001, 2, 360.00m, 270.00m, 90.00m, 0.00m, QuarterPastNineOnTheTwelfth)
    ];

    [Fact]
    public async Task emails_a_settled_folio_and_records_it()
    {
        await GivenEvents(TheHotel, SettledHistory);
        GivenTheEmailGatewayAccepts("msg-001");

        await WhenReceived(new ReviewFolioForMailing(bk001));

        ThenMessageSent(new RecordFolioSent(bk001, "ada@example.com", "msg-001"));
        ThenCaused(Specify<FolioSent>().With(x => x.BookingId, bk001).With(x => x.MessageId, "msg-001"));
        ThenOneEmailWasSent("ada@example.com", bk001);
    }

    [Fact]
    public async Task records_nothing_when_the_email_gateway_doesnt_accept_the_message()
    {
        await GivenEvents(TheHotel, SettledHistory);
        GivenTheEmailGatewayRefuses();

        await WhenReceived(new ReviewFolioForMailing(bk001));

        ThenTheActSucceeded();
        ThenNoMessageSent<RecordFolioSent>();
        ThenOneEmailWasSent("ada@example.com", bk001);
    }

    [Fact]
    public async Task leaves_a_folio_that_has_been_sent()
    {
        await GivenEvents(TheHotel, [.. SettledHistory, new FolioSent(bk001, "ada@example.com", "msg-001", QuarterPastNineOnTheTwelfth)]);

        await WhenReceived(new ReviewFolioForMailing(bk001));

        ThenTheActSucceeded();
        ThenNoMessageSent<RecordFolioSent>();
        ThenNoEmailWasSent();
    }

    [Fact]
    public async Task leaves_a_folio_whose_settlement_failed()
    {
        await GivenEvents(TheHotel,
            TwoNights(bk001),
            FolioHistory.CheckedIn(bk001),
            FolioHistory.CheckedOut(bk001, QuarterPastNineOnTheTwelfth),
            new FolioSettlementFailed(bk001, 0.00m, "Authorization expired", QuarterPastNineOnTheTwelfth));

        await WhenReceived(new ReviewFolioForMailing(bk001));

        ThenTheActSucceeded();
        ThenNoMessageSent<RecordFolioSent>();
        ThenNoEmailWasSent();
    }
}

// slice: send_folio, the command half
[BobcatFeature("Record Folio Sent")]
[BobcatSlice(SliceType = typeof(RecordFolioSent))]
public class record_folio_sent(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model

    [Fact]
    public async Task records_that_the_folio_was_sent()
    {
        await GivenEvents(TheHotel, Specify<FolioSettled>().With(x => x.BookingId, bk001).With(x => x.TotalCharges, 360.00m));

        await WhenReceived(new RecordFolioSent(bk001, "ada@example.com", "msg-001"));

        // sentAt is assigned by the system, so it is not compared
        ThenEvents(Specify<FolioSent>()
            .With(x => x.BookingId, bk001)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.MessageId, "msg-001"));
    }

    [Fact]
    public async Task does_nothing_for_a_folio_already_recorded_as_sent()
    {
        await GivenEvents(TheHotel,
            Specify<FolioSettled>().With(x => x.BookingId, bk001).With(x => x.TotalCharges, 360.00m),
            Specify<FolioSent>().With(x => x.BookingId, bk001).With(x => x.Email, "ada@example.com").With(x => x.MessageId, "msg-001"));

        await WhenReceived(new RecordFolioSent(bk001, "ada@example.com", "msg-001"));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_folio_that_hasnt_been_settled()
    {
        await WhenReceived(new RecordFolioSent(bk001, "ada@example.com", "msg-001"));

        ThenRefusedWith("This folio has not been settled");
        ThenNoEvents();
    }
}
