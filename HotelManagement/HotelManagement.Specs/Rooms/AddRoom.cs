namespace HotelManagement.Specs.Rooms;

// slice: add_room. The Manager adds a room. A room number is unique across the hotel, and Any is not a room type
[BobcatFeature("Add Room")]
[BobcatSlice(SliceType = typeof(AddRoom))]
public class add_room(AppFixture fixture) : HotelSpec(fixture)
{
    [Fact]
    public async Task add_a_room_to_empty_inventory()
    {
        await WhenPosted(Specify<AddRoom>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.Floor, 1)
            .With(x => x.RoomType, "double")
            .With(x => x.Capacity, 2));

        ThenEvents(Specify<RoomAdded>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.Floor, 1)
            .With(x => x.RoomType, "double")
            .With(x => x.Capacity, 2)
            .Tagged(new RoomNumber(101)));
    }

    [Fact]
    public async Task reject_duplicate_room_number()
    {
        await GivenEvents(TheHotel, new RoomAdded(101, 1, "double", 2, 180.00m));

        await WhenPosted(Specify<AddRoom>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.Floor, 1)
            .With(x => x.RoomType, "single")
            .With(x => x.Capacity, 1));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "A room with that number already exists"));
        ThenNoEvents();
    }

    [Fact]
    public async Task adds_a_second_room_when_the_number_differs_from_an_existing_one()
    {
        await GivenEvents(TheHotel, Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "double"));

        await WhenPosted(Specify<AddRoom>()
            .With(x => x.RoomNumber, 102)
            .With(x => x.Floor, 1)
            .With(x => x.RoomType, "double")
            .With(x => x.Capacity, 2));

        ThenEvents(Specify<RoomAdded>().With(x => x.RoomNumber, 102));
    }

    [Fact]
    public async Task rejects_a_duplicate_room_number_even_on_a_different_floor()
    {
        await GivenEvents(TheHotel, Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.Floor, 1).With(x => x.RoomType, "double"));

        await WhenPosted(Specify<AddRoom>().With(x => x.RoomNumber, 101).With(x => x.Floor, 2).With(x => x.RoomType, "double"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "A room with that number already exists"));
        ThenNoEvents();
    }

    [Fact]
    public async Task rejects_a_room_type_of_any()
    {
        await WhenPosted(Specify<AddRoom>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "any"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Any is reserved and cannot be a room type"));
        ThenNoEvents();
    }

    [Fact]
    public async Task rejects_a_room_type_of_ANY()
    {
        await WhenPosted(Specify<AddRoom>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "ANY"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Any is reserved and cannot be a room type"));
        ThenNoEvents();
    }

    // ---- Beyond the board's examples -------------------------------------------------------------------------

    [Fact]
    public async Task the_boundary_is_every_room_added_with_the_number()
    {
        await WhenPosted(new AddRoom(101, 1, "double", 2, 180.00m));

        ThenTheConsistencyBoundaryIs(EventTagQuery.For(new RoomNumber(101)).AndEventsOfType<RoomAdded>());
        ThenAConcurrentEventWouldConflict(Tagged(new RoomAdded(101, 3, "suite", 4, 400m), new RoomNumber(101)));
        ThenAConcurrentEventWouldNotConflict(Tagged(new RoomAdded(102, 1, "double", 2, 180m), new RoomNumber(102)));
    }
}
