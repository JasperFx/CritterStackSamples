using HotelManagement.Rooms;
using Marten;
using Wolverine.Attributes;

namespace HotelManagement.Availability;

/// <summary>
/// The Availability Maintainer. It hears, through Marten's event forwarding, about every event that changes its todo
/// list (the Booking Window and the Availability Horizon), and each time takes one pass over the list.
/// </summary>
[WolverineHandler]
public static class AvailabilityMaintainer
{
    public static MaintainAvailability Handle(RoomAdded e) => new();

    public static MaintainAvailability Handle(BookingWindowExtended e) => new();

    public static MaintainAvailability Handle(AvailabilityRolled e) => new();
}

#region sample_hotel_availability_maintainer

public static class MaintainAvailabilityHandler
{
    // The todo list: the window, and every room's horizon. Read here, so Handle stays a pure function
    public static async Task<(BookingWindow?, IReadOnlyList<AvailabilityHorizon>)> LoadAsync(
        MaintainAvailability pass, IQuerySession session, CancellationToken cancellation)
    {
        var window = await session.LoadAsync<BookingWindow>(BookingWindow.TheWindow, cancellation);
        var rooms = await session.Query<AvailabilityHorizon>().ToListAsync(cancellation);
        return (window, rooms);
    }

    // Each room behind the window (never seeded, or seeded short of requiredThrough) is rolled across the window.
    // With no window yet, nothing is rolled
    public static IEnumerable<RollAvailability> Handle(MaintainAvailability pass, BookingWindow? window, IReadOnlyList<AvailabilityHorizon> rooms)
    {
        if (window is null) yield break;

        foreach (var room in rooms.Where(x => x.SeededThrough is null || x.SeededThrough < window.RequiredThrough))
        {
            yield return new RollAvailability(room.RoomNumber, room.RoomType, room.Capacity, room.NightlyRate,
                window.WeekOf, window.RequiredThrough);
        }
    }
}

#endregion
