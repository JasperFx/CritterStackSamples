using HotelManagement.Bookings;
using HotelManagement.Stays;
using JasperFx;
using JasperFx.Events;
using Marten;
using Marten.Events.Projections;
using Wolverine.Http;

namespace HotelManagement.Rooms;

/// <summary>One cleaning job on the housekeeping list: a booking's room, on the guest's checkout date.</summary>
public class CleaningSchedule
{
    public const string Scheduled = "Scheduled";
    public const string NeedsCleaning = "Needs cleaning";
    public const string Clean = "Clean";

    [Identity] public Guid BookingId { get; set; }
    public int RoomNumber { get; set; }
    public DateOnly GuestCheckOut { get; set; }
    public string CleaningStatus { get; set; } = Scheduled;
}

/// <summary>
/// A job per booking. Room Readied names a room, not a booking, and cleans only that room's jobs that need cleaning,
/// so this projection works a batch of events at a time: it loads the jobs the batch can touch, folds the batch over
/// them in order, and stores what changed. A job booked and checked out in the same batch is then handled like any
/// other.
/// </summary>
public class CleaningScheduleProjection : IProjection
{
    public async Task ApplyAsync(IDocumentOperations ops, IReadOnlyList<IEvent> events, CancellationToken cancellation)
    {
        var bookings = events.Select(x => x.Data switch
        {
            RoomBooked e => e.BookingId,
            CheckedOut e => e.BookingId,
            _ => Guid.Empty
        }).Where(x => x != Guid.Empty).Distinct().ToArray();

        var rooms = events.Select(x => x.Data).OfType<RoomReadied>().Select(x => x.RoomNumber).Distinct().ToArray();

        var jobs = new Dictionary<Guid, CleaningSchedule>();
        foreach (var job in await ops.LoadManyAsync<CleaningSchedule>(cancellation, bookings)) jobs[job.BookingId] = job;
        if (rooms.Length > 0)
        {
            var waiting = await ops.Query<CleaningSchedule>()
                .Where(x => x.RoomNumber.In(rooms) && x.CleaningStatus == CleaningSchedule.NeedsCleaning)
                .ToListAsync(cancellation);
            foreach (var job in waiting) jobs.TryAdd(job.BookingId, job);
        }

        var changed = new HashSet<Guid>();
        foreach (var @event in events)
        {
            switch (@event.Data)
            {
                case RoomBooked e:
                    jobs[e.BookingId] = new CleaningSchedule
                    {
                        BookingId = e.BookingId,
                        RoomNumber = e.RoomNumber,
                        GuestCheckOut = e.CheckOut,
                        CleaningStatus = CleaningSchedule.Scheduled
                    };
                    changed.Add(e.BookingId);
                    break;

                case CheckedOut e when jobs.TryGetValue(e.BookingId, out var job):
                    job.CleaningStatus = CleaningSchedule.NeedsCleaning;
                    changed.Add(e.BookingId);
                    break;

                // Only the jobs whose guest has left: a booking not yet checked out keeps its job Scheduled
                case RoomReadied e:
                    foreach (var waiting in jobs.Values.Where(x => x.RoomNumber == e.RoomNumber && x.CleaningStatus == CleaningSchedule.NeedsCleaning))
                    {
                        waiting.CleaningStatus = CleaningSchedule.Clean;
                        changed.Add(waiting.BookingId);
                    }
                    break;
            }
        }

        foreach (var id in changed) ops.Store(jobs[id]);
    }
}

/// <summary>What the Maintenance UI lists.</summary>
public record CleaningJobs(IReadOnlyList<CleaningSchedule> Jobs);

public static class CleaningScheduleEndpoint
{
    /// <summary>The Maintenance UI: jobs by the guest's checkout date, then room.</summary>
    [WolverineGet("/api/cleaning-schedule")]
    public static async Task<CleaningJobs> Get(IQuerySession session, CancellationToken cancellation)
        => new(await session.Query<CleaningSchedule>()
            .OrderBy(x => x.GuestCheckOut)
            .ThenBy(x => x.RoomNumber)
            .ToListAsync(cancellation));
}
