using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Availability;

// The Availability Maintainer hears about rooms and weeks through Marten's event forwarding (Jeremy, round 3: a new
// week, and a new room, and never Availability Rolled)
[BobcatFeature("AvailabilityMaintainer")]
[BobcatSlice(SliceName = "AvailabilityMaintainer")]
public class availability_edge_cases(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "A room added while there is a window is rolled at once", Rule = "The Maintainer rolls every room behind the window through it")]
    public async Task a_room_added_while_there_is_a_window_is_rolled_at_once()
    {
        await GivenHistory(WeekHistory.Extended(new DateOnly(2026, 10, 12)));

        await WhenPosted(new AddRoom(new RoomNumber(101), 1, "Double", 2, 180.00m), "/api/rooms");

        ThenEvents(Specify<RoomAdded>());
        ThenCaused<AvailabilityRolled>();
    }

    [BobcatSpec(Name = "A new week rolls every room forward", Rule = "The Maintainer rolls every room behind the window through it")]
    public async Task a_new_week_rolls_every_room_forward()
    {
        await GivenHistory(
            RoomHistory.Added(roomNumber: 101), RoomHistory.Added(roomNumber: 102),
            WeekHistory.Extended(new DateOnly(2026, 10, 12)),
            RoomHistory.Rolled(roomNumber: 101, fromNight: new DateOnly(2026, 10, 12), throughNight: new DateOnly(2027, 4, 10)),
            RoomHistory.Rolled(roomNumber: 102, fromNight: new DateOnly(2026, 10, 12), throughNight: new DateOnly(2027, 4, 10)));

        await WhenReceived(new WeekElapsed(new DateOnly(2026, 10, 21)));

        ThenEvents(Specify<BookingWindowExtended>().With(x => x.WeekOf, new BookingWeek(new DateOnly(2026, 10, 19))));
        ThenMessagesSent<RollAvailability>(2);
    }
}
