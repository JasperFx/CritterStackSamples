namespace HotelManagement.Specs.Availability;

// slice: track_availability_horizon. One row per room: how far its availability has been seeded
[BobcatFeature("Track Availability Horizon")]
[BobcatSlice(SliceType = typeof(AvailabilityHorizon))]
public class track_availability_horizon(AppFixture fixture) : HotelSpec(fixture)
{
    [Fact]
    public async Task a_new_room_has_not_been_seeded()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double").With(x => x.Capacity, 2));

        await ThenReadModel<AvailabilityHorizon>(101, Specify<AvailabilityHorizon>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.RoomType, "Double")
            .With(x => x.Capacity, 2)
            .With(x => x.SeededThrough, null));
    }

    [Fact]
    public async Task a_roll_records_how_far_the_room_is_seeded()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101)
                .With(x => x.FromNight, new DateOnly(2026, 10, 12)).With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));

        await ThenReadModel<AvailabilityHorizon>(101, Specify<AvailabilityHorizon>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.SeededThrough, new DateOnly(2027, 4, 10)));
    }

    [Fact]
    public async Task a_later_roll_extends_it()
    {
        await GivenEvents(TheHotel,
            Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double"),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101).With(x => x.ThroughNight, new DateOnly(2027, 4, 10)),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101).With(x => x.ThroughNight, new DateOnly(2027, 4, 17)));

        await ThenReadModel<AvailabilityHorizon>(101, Specify<AvailabilityHorizon>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.SeededThrough, new DateOnly(2027, 4, 17)));
    }
}
