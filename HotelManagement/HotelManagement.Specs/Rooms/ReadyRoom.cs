namespace HotelManagement.Specs.Rooms;

// slice: ready_room. A Manager marks a room clean after a checkout
[BobcatFeature("Ready Room")]
[BobcatSlice(SliceType = typeof(ReadyRoom))]
public class ready_room(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model
    private readonly Guid bk002 = Guid.CreateVersion7(); // "bk-002" in the model

    [Fact]
    public async Task readies_a_room_after_a_checkout()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101));

        await WhenPosted(new ReadyRoom(101, "Sam"));

        // readiedAt is assigned by the system, so it is not compared
        ThenEvents(Specify<RoomReadied>().With(x => x.RoomNumber, 101).With(x => x.CleanedBy, "Sam"));
    }

    [Fact]
    public async Task refuses_a_room_that_was_never_added()
    {
        await WhenPosted(new ReadyRoom(101, "Sam"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "No room with that number exists"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_room_that_hasnt_been_checked_out()
    {
        await GivenEvents(TheHotel, Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"));

        await WhenPosted(new ReadyRoom(101, "Sam"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "This room has nothing to clean"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_room_already_readied_since_its_last_checkout()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101),
            Specify<RoomReadied>().With(x => x.RoomNumber, 101));

        await WhenPosted(new ReadyRoom(101, "Sam"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "This room has nothing to clean"));
        ThenNoEvents();
    }

    [Fact]
    public async Task readies_again_after_a_later_checkout()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101),
            Specify<RoomReadied>().With(x => x.RoomNumber, 101),
            Specify<CheckedOut>().With(x => x.BookingId, bk002).With(x => x.RoomNumber, 101));

        await WhenPosted(new ReadyRoom(101, "Sam"));

        ThenEvents(Specify<RoomReadied>().With(x => x.RoomNumber, 101).With(x => x.CleanedBy, "Sam"));
    }
}
