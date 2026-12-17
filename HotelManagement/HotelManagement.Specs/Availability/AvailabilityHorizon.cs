using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Availability;

// Howard Dierking's examples for 'track-availability-horizon' (domain-source/slices/track-availability-horizon.md), one specification each
[BobcatFeature("AvailabilityHorizon")]
[BobcatSlice(SliceType = typeof(AvailabilityHorizon))]
public class availability_horizon_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "A new room has not been seeded")]
    public async Task a_new_room_has_not_been_seeded()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, roomType: "Double", capacity: 2));


        await ThenReadModel<AvailabilityHorizon>(new RoomNumber(101), Specify<AvailabilityHorizon>()
                    .With(x => x.RoomType, "Double")
                    .With(x => x.Capacity, 2));
    }

    [BobcatSpec(Name = "A roll records how far the room is seeded")]
    public async Task a_roll_records_how_far_the_room_is_seeded()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                RoomHistory.Rolled(roomNumber: 101, fromNight: new DateOnly(2026, 10, 12), throughNight: new DateOnly(2027, 4, 10)));


        await ThenReadModel<AvailabilityHorizon>(new RoomNumber(101), Specify<AvailabilityHorizon>()
                    .With(x => x.SeededThrough, new DateOnly(2027, 4, 10)));
    }

    [BobcatSpec(Name = "A later roll extends it", Rule = "Seeded through only moves later")]
    public async Task a_later_roll_extends_it()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                RoomHistory.Rolled(roomNumber: 101, throughNight: new DateOnly(2027, 4, 10)),
                RoomHistory.Rolled(roomNumber: 101, throughNight: new DateOnly(2027, 4, 17)));


        await ThenReadModel<AvailabilityHorizon>(new RoomNumber(101), Specify<AvailabilityHorizon>()
                    .With(x => x.SeededThrough, new DateOnly(2027, 4, 17)));
    }
}
