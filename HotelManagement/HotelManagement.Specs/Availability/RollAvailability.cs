namespace HotelManagement.Specs.Availability;

// slice: roll_availability, the command half. Seeds one room across [fromNight, throughNight]; a repeat is harmless
[BobcatFeature("Roll Availability")]
[BobcatSlice(SliceType = typeof(RollAvailability))]
public class roll_availability(AppFixture fixture) : HotelSpec(fixture)
{
    [Fact]
    public async Task rolls_a_rooms_availability()
    {
        await GivenEvents(TheHotel, new RoomAdded(101, 1, "Double", 2, 180.00m));

        await WhenReceived(new RollAvailability(101, "Double", 2, 180.00m, new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10)));

        // rolledAt is assigned by the system, so it is not compared
        ThenEvents(Specify<AvailabilityRolled>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.RoomType, "Double")
            .With(x => x.Capacity, 2)
            .With(x => x.NightlyRate, 180.00m)
            .With(x => x.FromNight, new DateOnly(2026, 10, 12))
            .With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));
    }

    [Fact]
    public async Task refuses_a_room_that_was_never_added()
    {
        await WhenReceived(Specify<RollAvailability>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.FromNight, new DateOnly(2026, 10, 12))
            .With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));

        ThenRefusedWith("No room with that number exists");
        ThenNoEvents();
    }

    [Fact]
    public async Task does_nothing_when_the_room_is_already_seeded_that_far()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101)
                .With(x => x.FromNight, new DateOnly(2026, 10, 12)).With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));

        await WhenReceived(Specify<RollAvailability>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.FromNight, new DateOnly(2026, 10, 12))
            .With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [Fact]
    public async Task rolls_a_room_forward_into_a_new_week()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101)
                .With(x => x.FromNight, new DateOnly(2026, 10, 12)).With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));

        await WhenReceived(Specify<RollAvailability>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.FromNight, new DateOnly(2026, 10, 19))
            .With(x => x.ThroughNight, new DateOnly(2027, 4, 17)));

        ThenEvents(Specify<AvailabilityRolled>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.FromNight, new DateOnly(2026, 10, 19))
            .With(x => x.ThroughNight, new DateOnly(2027, 4, 17)));
    }
}

// slice: roll_availability, the automation half. The model gives the Booking Window and the Availability Horizon rows;
// these specifications arrange the events those rows are projected from, so the Roll Availability the maintainer
// issues runs too and its event is checked with ThenCaused
[BobcatFeature("Availability Maintainer")]
[BobcatSlice(SliceName = "Availability Maintainer")]
public class availability_maintainer(AppFixture fixture) : HotelSpec(fixture)
{
    [Fact]
    public async Task rolls_a_room_that_has_never_been_seeded()
    {
        await GivenEvents(TheHotel,
            new BookingWindowExtended(new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10)),
            new RoomAdded(101, 1, "Double", 2, 180.00m));

        await WhenReceived(new MaintainAvailability());

        ThenMessageSent(new RollAvailability(101, "Double", 2, 180.00m, new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10)));
        ThenCaused(Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101).With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));
    }

    [Fact]
    public async Task leaves_a_room_that_is_already_seeded_through_the_window()
    {
        await GivenEvents(TheHotel,
            new BookingWindowExtended(new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10)),
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101).With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));

        await WhenReceived(new MaintainAvailability());

        ThenTheActSucceeded();
        ThenNoMessageSent<RollAvailability>();
    }

    [Fact]
    public async Task rolls_only_the_rooms_behind_a_new_week()
    {
        await GivenEvents(TheHotel,
            new BookingWindowExtended(new DateOnly(2026, 10, 19), new DateOnly(2027, 4, 17)),
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101).With(x => x.ThroughNight, new DateOnly(2027, 4, 10)),
            Specify<RoomAdded>().With(x => x.RoomNumber, 102).With(x => x.RoomType, "Double"),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 102).With(x => x.ThroughNight, new DateOnly(2027, 4, 17)));

        await WhenReceived(new MaintainAvailability());

        ThenMessageSent(Specify<RollAvailability>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.FromNight, new DateOnly(2026, 10, 19))
            .With(x => x.ThroughNight, new DateOnly(2027, 4, 17)));
        ThenRollsWereIssuedFor(101);
    }

    [Fact]
    public async Task rolls_nothing_before_there_is_a_window()
    {
        await GivenEvents(TheHotel, Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"));

        await WhenReceived(new MaintainAvailability());

        ThenTheActSucceeded();
        ThenNoMessageSent<RollAvailability>();
    }

    // ---- Beyond the board's examples: the automation hears about the events through Marten's event forwarding --

    [Fact]
    public async Task a_room_added_inside_a_window_is_rolled_straight_away()
    {
        await GivenEvents(TheHotel, new BookingWindowExtended(new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10)));

        await WhenPosted(new AddRoom(101, 1, "Double", 2, 180.00m));

        ThenCaused(Specify<AvailabilityRolled>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.FromNight, new DateOnly(2026, 10, 12))
            .With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));
    }

    [Fact]
    public async Task a_new_week_rolls_every_room()
    {
        await GivenEvents(TheHotel,
            new BookingWindowExtended(new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10)),
            new RoomAdded(101, 1, "Double", 2, 180.00m),
            new AvailabilityRolled(101, "Double", 2, 180.00m, new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10), DateTimeOffset.UtcNow),
            new RoomAdded(102, 1, "Suite", 4, 320.00m),
            new AvailabilityRolled(102, "Suite", 4, 320.00m, new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10), DateTimeOffset.UtcNow));

        await WhenReceived(new WeekElapsed(new DateOnly(2026, 10, 21)));

        ThenCaused(
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101).With(x => x.FromNight, new DateOnly(2026, 10, 19)),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 102).With(x => x.FromNight, new DateOnly(2026, 10, 19)));
    }

    [Then("Roll Availability was issued for rooms {rooms} and no others")]
    public void ThenRollsWereIssuedFor(params int[] rooms)
    {
        var issued = TheMessagesSent.OfType<RollAvailability>().Select(x => x.RoomNumber).Order().ToArray();
        SpecAssert.Check("rooms rolled", string.Join(", ", issued), string.Join(", ", rooms.Order()));
    }
}
