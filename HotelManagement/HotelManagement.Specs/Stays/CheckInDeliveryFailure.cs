using HotelManagement.Specs.Support;
using Wolverine.Tracking;

namespace HotelManagement.Specs.Stays;

// Jeremy, round 9: when Kafka refuses GuestCheckedInV1, the sending failure rule retries 3 times and then pauses the
// topic's sender. The durable outbox keeps the message, and the slice's own events are recorded regardless
[BobcatFeature("CheckIn delivery failure")]
[BobcatSlice(SliceType = typeof(CheckIn))]
public class check_in_delivery_failure(AppFixture app) : HotelManagementHttpSpec(app)
{
    private static readonly Uri Topic = new("kafka://topic/guest-checked-in");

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

    [BobcatSpec(Name = "GuestCheckedInV1 that Kafka refuses is tried 4 times, and CheckedIn is recorded anyway")]
    public async Task check_in_is_recorded_when_kafka_refuses_its_integration_event()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", email: "ada@example.com"), GuestHistory.Registered(email: "ada@example.com"));
        GivenTheDateIs(new DateOnly(2026, 9, 10));
        await WhenPosted(new CheckIn(Ids.Booking("bk-001"), new GuestEmail("ada@example.com"), new RoomNumber(101)), "/api/check-ins");

        ThenEvents(typeof(CheckedIn));
        await ThenSendAttempts(Topic, 4);
    }
}
