using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Availability;

// Howard Dierking's examples for 'roll-availability' (domain-source/slices/roll-availability.md), one specification each
[BobcatFeature("AvailabilityMaintainer")]
[BobcatSlice(SliceName = "AvailabilityMaintainer")]
public class availability_maintainer_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Rolls a room's availability", Rule = "A roll seeds a room from the window's Monday through its required night")]
    public async Task rolls_a_room_s_availability()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, roomType: "Double", capacity: 2, nightlyRate: 180.00m));

        await WhenReceived(Specify<RollAvailability>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.RoomType, "Double")
                    .With(x => x.Capacity, 2)
                    .With(x => x.NightlyRate, 180.00m)
                    .With(x => x.FromNight, new DateOnly(2026, 10, 12))
                    .With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));

        ThenEvents(Specify<AvailabilityRolled>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.RoomType, "Double")
                    .With(x => x.Capacity, 2)
                    .With(x => x.NightlyRate, 180.00m)
                    .With(x => x.FromNight, new DateOnly(2026, 10, 12))
                    .With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));
    }

    [BobcatSpec(Name = "Refuses a room that was never added", Rule = "Only a room that was added can be rolled")]
    public async Task refuses_a_room_that_was_never_added()
    {
        await WhenReceived(Specify<RollAvailability>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.FromNight, new DateOnly(2026, 10, 12))
                    .With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));

        // Only an automation issues RollAvailability: "No room with that number exists" records nothing rather than failing
        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Does nothing when the room is already seeded that far", Rule = "A room already seeded through the night is left alone")]
    public async Task does_nothing_when_the_room_is_already_seeded_that_far()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                RoomHistory.Rolled(roomNumber: 101, fromNight: new DateOnly(2026, 10, 12), throughNight: new DateOnly(2027, 4, 10)));

        await WhenReceived(Specify<RollAvailability>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.FromNight, new DateOnly(2026, 10, 12))
                    .With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Rolls a room forward into a new week", Rule = "A roll seeds a room from the window's Monday through its required night")]
    public async Task rolls_a_room_forward_into_a_new_week()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                RoomHistory.Rolled(roomNumber: 101, fromNight: new DateOnly(2026, 10, 12), throughNight: new DateOnly(2027, 4, 10)));

        await WhenReceived(Specify<RollAvailability>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.FromNight, new DateOnly(2026, 10, 19))
                    .With(x => x.ThroughNight, new DateOnly(2027, 4, 17)));

        ThenEvents(Specify<AvailabilityRolled>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.FromNight, new DateOnly(2026, 10, 19))
                    .With(x => x.ThroughNight, new DateOnly(2027, 4, 17)));
    }

    [BobcatSpec(Name = "Rolls a room that has never been seeded", Rule = "The Maintainer rolls every room behind the window through it")]
    public async Task rolls_a_room_that_has_never_been_seeded()
    {
        await GivenReadModel(new BookingWindow { Id = "current", WeekOf = new DateOnly(2026, 10, 12), RequiredThrough = new DateOnly(2027, 4, 10) });
        await GivenReadModel(new AvailabilityHorizon { Id = new RoomNumber(101), RoomType = "Double", Capacity = 2, NightlyRate = 180.00m });

        await WhenReceived(WeekHistory.Extended(new DateOnly(2026, 10, 12)));

        ThenMessageSent(Specify<RollAvailability>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.RoomType, "Double")
                    .With(x => x.Capacity, 2)
                    .With(x => x.NightlyRate, 180.00m)
                    .With(x => x.FromNight, new DateOnly(2026, 10, 12))
                    .With(x => x.ThroughNight, new DateOnly(2027, 4, 10)));
    }

    [BobcatSpec(Name = "Leaves a room that is already seeded through the window", Rule = "The Maintainer rolls every room behind the window through it")]
    public async Task leaves_a_room_that_is_already_seeded_through_the_window()
    {
        await GivenReadModel(new BookingWindow { Id = "current", WeekOf = new DateOnly(2026, 10, 12), RequiredThrough = new DateOnly(2027, 4, 10) });
        await GivenReadModel(new AvailabilityHorizon { Id = new RoomNumber(101), SeededThrough = new DateOnly(2027, 4, 10) });

        await WhenReceived(WeekHistory.Extended(new DateOnly(2026, 10, 12)));

        ThenTheActSucceeded();
        ThenNoMessageSent<RollAvailability>();
    }

    [BobcatSpec(Name = "Rolls only the rooms behind a new week", Rule = "The Maintainer rolls every room behind the window through it")]
    public async Task rolls_only_the_rooms_behind_a_new_week()
    {
        await GivenReadModel(new BookingWindow { Id = "current", WeekOf = new DateOnly(2026, 10, 19), RequiredThrough = new DateOnly(2027, 4, 17) });
        await GivenReadModel(new AvailabilityHorizon { Id = new RoomNumber(101), SeededThrough = new DateOnly(2027, 4, 10) });
        await GivenReadModel(new AvailabilityHorizon { Id = new RoomNumber(102), SeededThrough = new DateOnly(2027, 4, 17) });

        await WhenReceived(WeekHistory.Extended(new DateOnly(2026, 10, 19)));

        ThenMessageSent(Specify<RollAvailability>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.FromNight, new DateOnly(2026, 10, 19))
                    .With(x => x.ThroughNight, new DateOnly(2027, 4, 17)));
    }

    [BobcatSpec(Name = "Rolls nothing before there is a window", Rule = "Nothing is rolled before there is a booking window")]
    public async Task rolls_nothing_before_there_is_a_window()
    {
        await GivenReadModel(new AvailabilityHorizon { Id = new RoomNumber(101) });

        await WhenReceived(WeekHistory.Extended(new DateOnly(2026, 10, 12)));

        ThenTheActSucceeded();
        ThenNoMessageSent<RollAvailability>();
    }
}
