using HotelManagement.Specs.Support;
using Wolverine.Tracking;

namespace HotelManagement.Specs.Folios;

// Jeremy, round 9: when Kafka refuses FolioSettledV1, the sending failure rule retries 3 times and then pauses the
// topic's sender. The durable outbox keeps the message, and the slice's own events are recorded regardless
[BobcatFeature("FolioSettler delivery failure")]
[BobcatSlice(SliceName = "FolioSettler")]
public class folio_settler_delivery_failure(AppFixture app) : HotelManagementHttpSpec(app)
{
    private static readonly Uri Topic = new("kafka://topic/folio-settled");

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        App.Host.SimulateSendFailures(Topic);
    }

    public override async ValueTask DisposeAsync()
    {
        App.Host.RestoreSends(Topic);

        // RestoreSends lets the stub accept again, but the sender the rule paused stays paused for 30 s and the next
        // specification's integration events would wait in the outbox: resume it now
        await App.Host.ResumeSendingTo(Topic);
        await base.DisposeAsync();
    }

    [BobcatSpec(Name = "FolioSettledV1 that Kafka refuses is tried 4 times, and FolioSettled is recorded anyway")]
    public async Task folio_settler_is_recorded_when_kafka_refuses_its_integration_event()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001"), BookingHistory.CheckedOut(bookingId: "bk-001"));
        GivenTheCaptureIsApproved();
        GivenTheChargeIsApproved();
        await WhenReceived(new SettleFolio(Ids.Booking("bk-001")));

        ThenEvents(typeof(FolioSettled));
        await ThenSendAttempts(Topic, 4);
    }
}
