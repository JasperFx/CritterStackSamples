using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Rooms;

// Howard Dierking's examples for 'view-room-inventory' (domain-source/slices/view-room-inventory.md), one specification each
[BobcatFeature("GET /api/rooms")]
[BobcatSlice(SliceName = "GET /api/rooms")]
public class get_api_rooms_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Lists every room that has been added")]
    public async Task lists_every_room_that_has_been_added()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, floor: 1, roomType: "Double", capacity: 2),
                RoomHistory.Added(roomNumber: 102, floor: 1, roomType: "Suite", capacity: 4));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var rooms = await WhenReading<RoomInventory[]>("/api/rooms");

        ThenMatches(rooms, Expect.Exactly(Specify<RoomInventory>()
                    .With(x => x.Id, new RoomNumber(101))
                    .With(x => x.Floor, 1)
                    .With(x => x.RoomType, "Double")
                    .With(x => x.Capacity, 2),
                Specify<RoomInventory>()
                    .With(x => x.Id, new RoomNumber(102))
                    .With(x => x.Floor, 1)
                    .With(x => x.RoomType, "Suite")
                    .With(x => x.Capacity, 4)));
    }

    [BobcatSpec(Name = "Lists rooms in room number order")]
    public async Task lists_rooms_in_room_number_order()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 205),
                RoomHistory.Added(roomNumber: 101));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var rooms = await WhenReading<RoomInventory[]>("/api/rooms");

        ThenMatches(rooms, Expect.Exactly(Specify<RoomInventory>()
                    .With(x => x.Id, new RoomNumber(101)),
                Specify<RoomInventory>()
                    .With(x => x.Id, new RoomNumber(205))));
    }

    [BobcatSpec(Name = "Lists nothing when no rooms have been added")]
    public async Task lists_nothing_when_no_rooms_have_been_added()
    {
        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does
        await AfterAsyncDaemonsCatchUpAsync();
        var rooms = await WhenReading<RoomInventory[]>("/api/rooms");

        ThenMatches(rooms, Expect.NoItems());
    }

    [BobcatSpec(Name = "A booking does not remove a room from the inventory")]
    public async Task a_booking_does_not_remove_a_room_from_the_inventory()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                BookingHistory.Booked(roomNumber: 101));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var rooms = await WhenReading<RoomInventory[]>("/api/rooms");

        ThenMatches(rooms, Expect.Exactly(Specify<RoomInventory>()
                    .With(x => x.Id, new RoomNumber(101))));
    }
}
