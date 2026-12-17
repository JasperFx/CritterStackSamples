using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Rooms;

// Howard Dierking's examples for 'add-room' (domain-source/slices/add-room.md), one specification each
[BobcatFeature("AddRoom")]
[BobcatSlice(SliceType = typeof(AddRoom))]
public class add_room_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Add a room to empty inventory")]
    public async Task add_a_room_to_empty_inventory()
    {
        await WhenPosted(Specify<AddRoom>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Floor, 1)
                    .With(x => x.RoomType, "double")
                    .With(x => x.Capacity, 2), "/api/rooms");

        ThenEvents(Specify<RoomAdded>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Floor, 1)
                    .With(x => x.RoomType, "double")
                    .With(x => x.Capacity, 2));
    }

    [BobcatSpec(Name = "Reject duplicate room number", Rule = "At most one room per room number")]
    public async Task reject_duplicate_room_number()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, floor: 1, roomType: "double", capacity: 2));

        await WhenPosted(Specify<AddRoom>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Floor, 1)
                    .With(x => x.RoomType, "single")
                    .With(x => x.Capacity, 1), "/api/rooms");

        await ThenRefused("room-already-exists", "A room with that number already exists", 409);
    }

    [BobcatSpec(Name = "Adds a second room when the number differs from an existing one", Rule = "At most one room per room number")]
    public async Task adds_a_second_room_when_the_number_differs_from_an_existing_one()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101));

        await WhenPosted(Specify<AddRoom>()
                    .With(x => x.RoomNumber, new RoomNumber(102))
                    .With(x => x.Floor, 1)
                    .With(x => x.RoomType, "double")
                    .With(x => x.Capacity, 2), "/api/rooms");

        ThenEvents(Specify<RoomAdded>()
                    .With(x => x.RoomNumber, new RoomNumber(102)));
    }

    [BobcatSpec(Name = "Rejects a duplicate room number even on a different floor", Rule = "At most one room per room number")]
    public async Task rejects_a_duplicate_room_number_even_on_a_different_floor()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, floor: 1));

        await WhenPosted(Specify<AddRoom>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Floor, 2), "/api/rooms");

        await ThenRefused("room-already-exists", "A room with that number already exists", 409);
    }

    [BobcatSpec(Name = "Rejects a room type of any", Rule = "Any is reserved and cannot be a room type, compared without regard to case")]
    public async Task rejects_a_room_type_of_any()
    {
        await WhenPosted(Specify<AddRoom>()
                    .With(x => x.RoomType, "any"), "/api/rooms");

        await ThenRefused("room-type-reserved", "Any is reserved and cannot be a room type");
    }

    [BobcatSpec(Name = "Rejects a room type of ANY", Rule = "Any is reserved and cannot be a room type, compared without regard to case")]
    public async Task rejects_a_room_type_of_any_in_capitals()
    {
        await WhenPosted(Specify<AddRoom>()
                    .With(x => x.RoomType, "ANY"), "/api/rooms");

        await ThenRefused("room-type-reserved", "Any is reserved and cannot be a room type");
    }
}
