using HotelManagement.Specs.Support;
using Wolverine.Tracking;

namespace HotelManagement.Specs.Guests;

// Jeremy, round 9: when Kafka refuses GuestRegisteredV1, the sending failure rule retries 3 times and then pauses the
// topic's sender. The durable outbox keeps the message, and the slice's own events are recorded regardless
[BobcatFeature("Register delivery failure")]
[BobcatSlice(SliceType = typeof(Register))]
public class register_delivery_failure(AppFixture app) : HotelManagementHttpSpec(app)
{
    private static readonly Uri Topic = new("kafka://topic/guest-registered");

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

    [BobcatSpec(Name = "GuestRegisteredV1 that Kafka refuses is tried 4 times, and Registered is recorded anyway")]
    public async Task register_is_recorded_when_kafka_refuses_its_integration_event()
    {
        await WhenPosted(new Register("Ada Lovelace", new GuestEmail("ada@example.com"), "secret"), "/api/guests");

        ThenEvents(typeof(Registered));
        await ThenSendAttempts(Topic, 4);
    }
}
