using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Folios;

// The Folio Settler and the Folio Mailer hear about checkouts and settlements through Marten's event forwarding:
// these prove the wiring end to end, and the mailer's later pass (Jeremy, round 4)
[BobcatFeature("FolioMailer")]
[BobcatSlice(SliceName = "FolioMailer")]
public class folio_edge_cases(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "A checkout settles the folio and emails it to the guest")]
    public async Task a_checkout_settles_the_folio_and_emails_it_to_the_guest()
    {
        await GivenHistory(
            BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, email: "ada@example.com",
                checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
            BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com"));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero));
        GivenTheCaptureIsApproved();
        GivenTheChargeIsApproved();
        GivenTheEmailIsAccepted("msg-001");

        await WhenPosted(new CheckOut(Ids.Booking("bk-001"), new GuestEmail("ada@example.com")), "/api/check-outs");

        ThenEvents(Specify<CheckedOut>());
        ThenCaused<FolioSettled>();
        ThenCaused<FolioSent>();
        ThenMessageSent<FolioSettledV1>();
    }

    [BobcatSpec(Name = "An email the gateway doesn't accept is tried again 15 minutes later", Rule = "Sent is recorded only once the email gateway accepts the message")]
    public async Task an_email_the_gateway_doesn_t_accept_is_tried_again_15_minutes_later()
    {
        await GivenReadModel(new Folio { Id = Ids.Booking("bk-001").Value, Email = new GuestEmail("ada@example.com"), Status = "Settled" });
        GivenTheEmailIsNotAccepted();

        await WhenReceived(new MailFolio(Ids.Booking("bk-001")));

        ThenNoMessageSent<RecordFolioSent>();
        ThenMessageScheduled<MailFolio>(TimeSpan.FromMinutes(15));
    }

    [BobcatSpec(Name = "The email goes out with the booking as its idempotency key")]
    public async Task the_email_goes_out_with_the_booking_as_its_idempotency_key()
    {
        await GivenReadModel(new Folio { Id = Ids.Booking("bk-001").Value, Email = new GuestEmail("ada@example.com"), Status = "Settled" });
        GivenTheEmailIsAccepted("msg-001");

        await WhenReceived(new MailFolio(Ids.Booking("bk-001")));

        ThenTheEmailIsSent("ada@example.com", Ids.Booking("bk-001").Value);
    }
}
