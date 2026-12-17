using HotelManagement.Rooms;
using Wolverine.Persistence;

namespace HotelManagement.Availability;

// The Availability Maintainer keeps every room seeded across the booking window. Jeremy, round 3: it looks when the
// window is extended (every room behind it) and when a room is added (that room); Availability Rolled triggers nothing.
// Its reads are declarative, so Wolverine loads them together (one batched query on Marten) and the handlers stay
// pure functions of what was loaded
public static class AvailabilityMaintainerAutomationHandler
{
    // The window is a singleton document: [FirstOrDefault], since there is no id on the event to load it by
    public static IEnumerable<RollAvailability> Handle(BookingWindowExtended _,
        [FirstOrDefault] BookingWindow? window, [All] IReadOnlyList<AvailabilityHorizon> horizons)
        => window is null ? [] : RollsBehind(window, horizons);

    public static IEnumerable<RollAvailability> Handle(RoomAdded added,
        [FirstOrDefault] BookingWindow? window, [Entity(nameof(RoomAdded.RoomNumber))] AvailabilityHorizon? horizon)
        => window is null || horizon is null ? [] : RollsBehind(window, [horizon]);

    // A room is behind when it was never seeded, or seeded short of the window's required night
    public static IEnumerable<RollAvailability> RollsBehind(BookingWindow window, IEnumerable<AvailabilityHorizon> horizons)
        => horizons
            .Where(x => x.SeededThrough is null || x.SeededThrough < window.RequiredThrough)
            .Select(x => new RollAvailability(x.Id, x.RoomType, x.Capacity, x.NightlyRate, window.WeekOf, window.RequiredThrough));
}
