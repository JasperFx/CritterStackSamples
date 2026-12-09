namespace HotelManagement.Specs.Rooms;

// slice: view_room_inventory. Every room, in room number order, beneath the Add Room form
[BobcatFeature("View Room Inventory")]
[BobcatSlice(SliceType = typeof(RoomInventory))]
public class view_room_inventory(AppFixture fixture) : HotelSpec(fixture)
{
    [Fact]
    public async Task lists_every_room_that_has_been_added()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.Floor, 1).With(x => x.RoomType, "Double").With(x => x.Capacity, 2),
            Specify<RoomAdded>().With(x => x.RoomNumber, 102).With(x => x.Floor, 1).With(x => x.RoomType, "Suite").With(x => x.Capacity, 4));

        var rooms = await WhenReading<RoomInventoryList>("/api/rooms");

        ThenMatches(rooms, Specify<RoomInventoryList>().With(x => x.Rooms, Expect.InAnyOrder(
            Specify<RoomInventory>().With(x => x.RoomNumber, 101).With(x => x.Floor, 1).With(x => x.RoomType, "Double").With(x => x.Capacity, 2),
            Specify<RoomInventory>().With(x => x.RoomNumber, 102).With(x => x.Floor, 1).With(x => x.RoomType, "Suite").With(x => x.Capacity, 4))));
    }

    [Fact]
    public async Task lists_rooms_in_room_number_order()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 205).With(x => x.RoomType, "Double"),
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"));

        var rooms = await WhenReading<RoomInventoryList>("/api/rooms");

        ThenMatches(rooms, Specify<RoomInventoryList>().With(x => x.Rooms, Expect.Exactly(
            Specify<RoomInventory>().With(x => x.RoomNumber, 101),
            Specify<RoomInventory>().With(x => x.RoomNumber, 205))));
    }

    [Fact]
    public async Task lists_nothing_when_no_rooms_have_been_added()
    {
        var rooms = await WhenReading<RoomInventoryList>("/api/rooms");

        ThenMatches(rooms, Specify<RoomInventoryList>().With(x => x.Rooms, Expect.NoItems()));
    }

    [Fact]
    public async Task a_booking_does_not_remove_a_room_from_the_inventory()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<RoomBooked>().With(x => x.RoomNumber, 101));

        var rooms = await WhenReading<RoomInventoryList>("/api/rooms");

        ThenMatches(rooms, Specify<RoomInventoryList>().With(x => x.Rooms, Expect.InAnyOrder(Specify<RoomInventory>().With(x => x.RoomNumber, 101))));
    }
}
