using HotelManagement.Bookings;
using HotelManagement.Infrastructure;
using HotelManagement.Rooms;
using HotelManagement.Stays;
using JasperFx.Events;
using Marten;
using Marten.Events.Projections;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace HotelManagement.Availability;

/// <summary>One room on one night: the read model's key is (RoomNumber, Night), which no event carries.</summary>
public class RoomAvailability
{
    public string Id { get; set; } = "";
    public int RoomNumber { get; set; }
    public DateOnly Night { get; set; }
    public string RoomType { get; set; } = "";
    public int Capacity { get; set; }
    public decimal NightlyRate { get; set; }
    public bool IsAvailable { get; set; }

    public static string IdFor(int roomNumber, DateOnly night) => $"{roomNumber}:{night:yyyy-MM-dd}";
}

#region sample_hotel_room_availability_projection

/// <summary>
/// No event has a night: each names a range of them, which this projection expands. Availability Rolled seeds
/// [fromNight, throughNight] and drops the room's nights before fromNight; Room Booked takes [checkIn, checkOut);
/// Checked Out gives back the nights from the day of checkout up to the booking's checkOut. It works a batch at a
/// time: it loads every night of the rooms the batch touches, folds the batch over them in order, and writes what
/// changed, so a room rolled and booked in the same batch comes out right.
/// </summary>
public class RoomAvailabilityProjection : IProjection
{
    public async Task ApplyAsync(IDocumentOperations ops, IReadOnlyList<IEvent> events, CancellationToken cancellation)
    {
        var rooms = events.Select(x => x.Data switch
        {
            AvailabilityRolled e => e.RoomNumber,
            RoomBooked e => e.RoomNumber,
            CheckedOut e => e.RoomNumber,
            _ => (int?)null
        }).OfType<int>().Distinct().ToArray();

        if (rooms.Length == 0) return;

        var nights = (await ops.Query<RoomAvailability>().Where(x => x.RoomNumber.In(rooms)).ToListAsync(cancellation))
            .ToDictionary(x => x.Id);
        var changed = new HashSet<string>();
        var removed = new HashSet<string>();

        foreach (var @event in events)
        {
            switch (@event.Data)
            {
                case AvailabilityRolled e:
                    // The roll's fromNight is the new start of the room's calendar
                    foreach (var past in nights.Values.Where(x => x.RoomNumber == e.RoomNumber && x.Night < e.FromNight).ToList())
                    {
                        nights.Remove(past.Id);
                        changed.Remove(past.Id);
                        removed.Add(past.Id);
                    }

                    for (var night = e.FromNight; night <= e.ThroughNight; night = night.AddDays(1))
                    {
                        var id = RoomAvailability.IdFor(e.RoomNumber, night);
                        if (!nights.TryGetValue(id, out var row))
                        {
                            // A new night is free; a night already seeded keeps whatever booking it has
                            row = new RoomAvailability { Id = id, RoomNumber = e.RoomNumber, Night = night, IsAvailable = true };
                            nights[id] = row;
                        }

                        row.RoomType = e.RoomType;
                        row.Capacity = e.Capacity;
                        row.NightlyRate = e.NightlyRate;
                        changed.Add(id);
                        removed.Remove(id);
                    }

                    break;

                case RoomBooked e:
                    mark(e.RoomNumber, HotelPolicy.Nights(e.CheckIn, e.CheckOut), false);
                    break;

                // An early checkout gives back the nights the guest no longer needs; one on or after the checkOut
                // date frees nothing
                case CheckedOut e:
                    mark(e.RoomNumber, HotelPolicy.Nights(HotelPolicy.DateOf(e.CheckedOutAt), e.CheckOut), true);
                    break;
            }
        }

        foreach (var id in removed) ops.Delete<RoomAvailability>(id);
        foreach (var id in changed) ops.Store(nights[id]);

        // Only nights that have been seeded: a booking outside the seeded calendar creates none
        void mark(int roomNumber, IEnumerable<DateOnly> range, bool available)
        {
            foreach (var night in range)
            {
                if (!nights.TryGetValue(RoomAvailability.IdFor(roomNumber, night), out var row)) continue;
                row.IsAvailable = available;
                changed.Add(row.Id);
            }
        }
    }
}

#endregion

#region sample_hotel_room_availability_query

/// <summary>What the Booking Screen offers: every night of the stay, for each room that is free on all of them.</summary>
public record AvailableRooms(IReadOnlyList<RoomAvailability> Nights);

public static class RoomAvailabilityEndpoint
{
    /// <summary>The Booking Screen's choice that means a room of any type.</summary>
    public const string AnyRoomType = "Any";

    // Two searches are malformed rather than empty: a stay of no nights, and no room type. A blank room type is not Any
    public static ProblemDetails Validate(string? roomType, DateOnly checkIn, DateOnly checkOut)
    {
        if (checkOut <= checkIn) return Refusals.InvalidStayDates.ToProblem();
        if (string.IsNullOrWhiteSpace(roomType)) return Refusals.RoomTypeRequired.ToProblem();
        return WolverineContinue.NoProblems;
    }

    /// <summary>
    /// A room qualifies when the count of its available rows in [checkIn, checkOut), counting only nights on or after
    /// today, equals the number of nights requested. Written the other way round ("no unavailable night"), a stay past
    /// the seeded window would match every room instead of none.
    /// </summary>
    [WolverineGet("/api/availability")]
    public static async Task<AvailableRooms> Get(string roomType, int capacity, DateOnly checkIn, DateOnly checkOut,
        IQuerySession session, TimeProvider time, CancellationToken cancellation)
    {
        var today = time.Today();
        var nightsRequested = HotelPolicy.NightsBetween(checkIn, checkOut);
        var anyType = string.Equals(roomType, AnyRoomType, StringComparison.OrdinalIgnoreCase);

        var available = await session.Query<RoomAvailability>()
            .Where(x => x.Night >= checkIn && x.Night < checkOut && x.Night >= today && x.IsAvailable && x.Capacity >= capacity)
            .ToListAsync(cancellation);

        return new AvailableRooms(available
            .Where(x => anyType || string.Equals(x.RoomType, roomType, StringComparison.OrdinalIgnoreCase))
            .GroupBy(x => x.RoomNumber)
            .Where(room => room.Count() == nightsRequested)
            .SelectMany(room => room)
            .OrderBy(x => x.RoomNumber).ThenBy(x => x.Night)
            .ToList());
    }
}

#endregion
