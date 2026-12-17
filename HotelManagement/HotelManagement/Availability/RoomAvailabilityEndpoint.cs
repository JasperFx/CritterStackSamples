using HotelManagement.Infrastructure;
using Marten;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace HotelManagement.Availability;

// The Booking Screen's search. The candidates come from a query plan (Load), so the endpoint itself stays a
// synchronous function of what was loaded
public static class RoomAvailabilityEndpoint
{
    public static ProblemDetails Validate(string? roomType, DateOnly checkIn, DateOnly checkOut)
    {
        if (checkOut <= checkIn) return Refusal.BadRequest("invalid-stay-dates", "Check-out must be after check-in");

        // A blank room type does not mean Any: Any is an explicit choice
        if (string.IsNullOrWhiteSpace(roomType)) return Refusal.BadRequest("room-type-required", "Choose a room type, or Any");

        return WolverineContinue.NoProblems;
    }

    public static RoomsSeededThrough Load(string roomType, int capacity, DateOnly checkIn, DateOnly checkOut)
        => new(roomType, capacity, checkIn, checkOut);

    // A room qualifies when the count of its available nights in [checkIn, checkOut), counting only nights from today,
    // equals the number of nights asked for. Written that way round, a stay past the seeded window matches nothing
    [WolverineGet("/api/availability")]
    public static AvailableNight[] Get(DateOnly checkIn, DateOnly checkOut, IReadOnlyList<RoomAvailability> candidates,
        HotelClock clock)
    {
        var today = clock.Today;
        var nights = Enumerable.Range(0, checkOut.DayNumber - checkIn.DayNumber).Select(checkIn.AddDays).ToArray();

        return candidates
            .Where(room => nights.Count(night => night >= today && room.IsAvailable(night)) == nights.Length)
            .OrderBy(room => room.Id.Value)
            .SelectMany(room => nights.Select(night =>
                new AvailableNight(room.Id, night, room.RoomType, room.Capacity, room.NightlyRate, true)))
            .ToArray();
    }
}

// The rooms of the type and size asked for whose seeded calendar covers the stay: the indexed part of the search
public class RoomsSeededThrough(string roomType, int capacity, DateOnly checkIn, DateOnly checkOut)
    : QueryListPlan<RoomAvailability>
{
    public override IQueryable<RoomAvailability> Query(IQuerySession session)
    {
        var lastNight = checkOut.AddDays(-1);
        var rooms = session.Query<RoomAvailability>()
            .Where(x => x.Capacity >= capacity && x.FirstNight <= checkIn && x.LastNight >= lastNight);

        return string.Equals(roomType, "Any", StringComparison.OrdinalIgnoreCase)
            ? rooms
            : rooms.Where(x => x.RoomType == roomType);
    }
}
