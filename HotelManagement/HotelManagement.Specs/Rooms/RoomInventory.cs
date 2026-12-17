using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Rooms;

[BobcatFeature("RoomInventory")]
[BobcatSlice(SliceType = typeof(RoomInventory))]
public class room_inventory_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "A room added is a row of the inventory, keyed by its number")]
    public async Task a_room_added_is_a_row_of_the_inventory_keyed_by_its_number()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, floor: 1, roomType: "Double", capacity: 2, nightlyRate: 180.00m));

        await ThenReadModel<RoomInventory>(new RoomNumber(101), Specify<RoomInventory>()
            .With(x => x.Floor, 1)
            .With(x => x.RoomType, "Double")
            .With(x => x.Capacity, 2)
            .With(x => x.NightlyRate, 180.00m));
    }
}
