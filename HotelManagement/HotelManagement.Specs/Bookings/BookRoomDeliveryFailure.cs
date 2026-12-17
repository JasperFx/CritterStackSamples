using HotelManagement.Specs.Support;
using Wolverine.Tracking;

namespace HotelManagement.Specs.Bookings;

// Jeremy, round 9: when Kafka refuses RoomBookedV1, the sending failure rule retries 3 times and then pauses the
// topic's sender. The durable outbox keeps the message, and the slice's own events are recorded regardless
[BobcatFeature("BookRoom delivery failure")]
[BobcatSlice(SliceType = typeof(BookRoom))]
public class book_room_delivery_failure(AppFixture app) : HotelManagementHttpSpec(app)
{
    private static readonly Uri Topic = new("kafka://topic/room-booked");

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

    [BobcatSpec(Name = "RoomBookedV1 that Kafka refuses is tried 4 times, and RoomBooked is recorded anyway")]
    public async Task book_room_is_recorded_when_kafka_refuses_its_integration_event()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101), GuestHistory.Registered(email: "ada@example.com"));
        GivenTheDateIs(new DateOnly(2026, 8, 1));
        GivenTheHoldIsApproved("auth-001");
        await WhenPosted(new BookRoom(new GuestEmail("ada@example.com"), new RoomNumber(101), new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 12), "tok-visa-4242"), "/api/bookings");

        ThenEvents(typeof(RoomBooked));
        await ThenSendAttempts(Topic, 4);
    }
}
