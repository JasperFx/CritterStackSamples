using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Rooms;

// Howard Dierking's examples for 'ready-room' (domain-source/slices/ready-room.md), one specification each
[BobcatFeature("ReadyRoom")]
[BobcatSlice(SliceType = typeof(ReadyRoom))]
public class ready_room_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Readies a room after a checkout")]
    public async Task readies_a_room_after_a_checkout()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                BookingHistory.CheckedOut(bookingId: "bk-001", roomNumber: 101));

        await WhenPosted(Specify<ReadyRoom>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CleanedBy, "Sam"), "/api/rooms/ready");

        ThenEvents(Specify<RoomReadied>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CleanedBy, "Sam"));
    }

    [BobcatSpec(Name = "Refuses a room that was never added", Rule = "Only a room that was added can be readied")]
    public async Task refuses_a_room_that_was_never_added()
    {
        await WhenPosted(Specify<ReadyRoom>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CleanedBy, "Sam"), "/api/rooms/ready");

        await ThenRefused("room-not-found", "No room with that number exists");
    }

    [BobcatSpec(Name = "Refuses a room that hasn't been checked out", Rule = "A room is readied only after a checkout it has not been readied since")]
    public async Task refuses_a_room_that_hasn_t_been_checked_out()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101));

        await WhenPosted(Specify<ReadyRoom>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CleanedBy, "Sam"), "/api/rooms/ready");

        await ThenRefused("room-already-clean", "This room has nothing to clean");
    }

    [BobcatSpec(Name = "Refuses a room already readied since its last checkout", Rule = "A room is readied only after a checkout it has not been readied since")]
    public async Task refuses_a_room_already_readied_since_its_last_checkout()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                BookingHistory.CheckedOut(bookingId: "bk-001", roomNumber: 101),
                RoomHistory.Readied(roomNumber: 101));

        await WhenPosted(Specify<ReadyRoom>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CleanedBy, "Sam"), "/api/rooms/ready");

        await ThenRefused("room-already-clean", "This room has nothing to clean");
    }

    [BobcatSpec(Name = "Readies again after a later checkout", Rule = "A room is readied only after a checkout it has not been readied since")]
    public async Task readies_again_after_a_later_checkout()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                BookingHistory.CheckedOut(bookingId: "bk-001", roomNumber: 101),
                RoomHistory.Readied(roomNumber: 101),
                BookingHistory.CheckedOut(bookingId: "bk-002", roomNumber: 101));

        await WhenPosted(Specify<ReadyRoom>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CleanedBy, "Sam"), "/api/rooms/ready");

        ThenEvents(Specify<RoomReadied>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CleanedBy, "Sam"));
    }
}
