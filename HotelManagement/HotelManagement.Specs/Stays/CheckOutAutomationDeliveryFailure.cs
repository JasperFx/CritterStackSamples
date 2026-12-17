using HotelManagement.Specs.Support;
using Wolverine.Tracking;

namespace HotelManagement.Specs.Stays;

// Jeremy, round 9: when Kafka refuses GuestCheckedOutV1, the sending failure rule retries 3 times and then pauses the
// topic's sender. The durable outbox keeps the message, and the slice's own events are recorded regardless
[BobcatFeature("CheckOutAutomation delivery failure")]
[BobcatSlice(SliceName = "CheckOutAutomation")]
public class check_out_automation_delivery_failure(AppFixture app) : HotelManagementHttpSpec(app)
{
    private static readonly Uri Topic = new("kafka://topic/guest-checked-out");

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

    [BobcatSpec(Name = "GuestCheckedOutV1 that Kafka refuses is tried 4 times, and CheckedOut is recorded anyway")]
    public async Task check_out_automation_is_recorded_when_kafka_refuses_its_integration_event()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com", checkOut: new DateOnly(2026, 9, 12)), GuestHistory.Left(email: "ada@example.com"));
        GivenTheTimeIs(new DateTimeOffset(2026, 9, 12, 11, 0, 0, TimeSpan.Zero));
        await WhenReceived(new CheckOutDepartedGuest(Ids.Booking("bk-001"), new GuestEmail("ada@example.com")));

        ThenEvents(typeof(CheckedOut));
        await ThenSendAttempts(Topic, 4);
    }
}
