using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Folios;

// Howard Dierking's examples for 'send-folio' (domain-source/slices/send-folio.md), one specification each
[BobcatFeature("FolioMailer")]
[BobcatSlice(SliceName = "FolioMailer")]
public class folio_mailer_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Emails a settled folio and records it")]
    public async Task emails_a_settled_folio_and_records_it()
    {
        await GivenReadModel(new Folio { Id = Ids.Booking("bk-001").Value, Email = new GuestEmail("ada@example.com"), GuestName = "Ada Lovelace", RoomNumber = new RoomNumber(101), CheckIn = new DateOnly(2026, 9, 10), CheckOut = new DateOnly(2026, 9, 12), NightsCharged = 2, TotalCharges = 360.00m, CapturedAmount = 270.00m, ChargedAmount = 90.00m, Status = "Settled" });
        GivenTheEmailIsAccepted("msg-001");

        await WhenReceived(BookingHistory.Settled(bookingId: "bk-001"));

        ThenMessageSent(Specify<RecordFolioSent>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.MessageId, "msg-001"));
    }

    [BobcatSpec(Name = "Records nothing when the email gateway doesn't accept the message", Rule = "Sent is recorded only once the email gateway accepts the message")]
    public async Task records_nothing_when_the_email_gateway_doesn_t_accept_the_message()
    {
        await GivenReadModel(new Folio { Id = Ids.Booking("bk-001").Value, Email = new GuestEmail("ada@example.com"), GuestName = "Ada Lovelace", RoomNumber = new RoomNumber(101), CheckIn = new DateOnly(2026, 9, 10), CheckOut = new DateOnly(2026, 9, 12), NightsCharged = 2, TotalCharges = 360.00m, CapturedAmount = 270.00m, ChargedAmount = 90.00m, Status = "Settled" });
        GivenTheEmailIsNotAccepted();

        await WhenReceived(BookingHistory.Settled(bookingId: "bk-001"));

        ThenTheActSucceeded();
        ThenNoMessageSent<RecordFolioSent>();
    }

    [BobcatSpec(Name = "Leaves a folio that has been sent", Rule = "A folio is recorded as sent once")]
    public async Task leaves_a_folio_that_has_been_sent()
    {
        await GivenReadModel(new Folio { Id = Ids.Booking("bk-001").Value, Status = "Sent" });

        await WhenReceived(BookingHistory.Settled(bookingId: "bk-001"));

        ThenTheActSucceeded();
        ThenNoMessageSent<RecordFolioSent>();
    }

    [BobcatSpec(Name = "Leaves a folio whose settlement failed", Rule = "Only a settled folio is sent")]
    public async Task leaves_a_folio_whose_settlement_failed()
    {
        await GivenReadModel(new Folio { Id = Ids.Booking("bk-001").Value, Status = "Settlement failed" });

        await WhenReceived(BookingHistory.Settled(bookingId: "bk-001"));

        ThenTheActSucceeded();
        ThenNoMessageSent<RecordFolioSent>();
    }

    [BobcatSpec(Name = "Records that the folio was sent")]
    public async Task records_that_the_folio_was_sent()
    {
        await GivenHistory(BookingHistory.Settled(bookingId: "bk-001", totalCharges: 360.00m));

        await WhenReceived(Specify<RecordFolioSent>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.MessageId, "msg-001"));

        ThenEvents(Specify<FolioSent>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.MessageId, "msg-001"));
    }

    [BobcatSpec(Name = "Does nothing for a folio already recorded as sent", Rule = "A folio is recorded as sent once")]
    public async Task does_nothing_for_a_folio_already_recorded_as_sent()
    {
        await GivenHistory(BookingHistory.Settled(bookingId: "bk-001", totalCharges: 360.00m),
                BookingHistory.Sent(bookingId: "bk-001", email: "ada@example.com", messageId: "msg-001"));

        await WhenReceived(Specify<RecordFolioSent>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.MessageId, "msg-001"));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Refuses a folio that hasn't been settled", Rule = "Only a settled folio is sent")]
    public async Task refuses_a_folio_that_hasn_t_been_settled()
    {
        await WhenReceived(Specify<RecordFolioSent>()
                    .With(x => x.BookingId, Ids.Booking("bk-001"))
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.MessageId, "msg-001"));

        // Only an automation issues RecordFolioSent: "This folio has not been settled" records nothing rather than failing
        ThenTheActSucceeded();
        ThenNoEvents();
    }
}
