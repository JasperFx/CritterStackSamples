using HotelManagement.Bookings;
using HotelManagement.Stays;
using JasperFx.Events;
using Marten;
using Marten.Events.Projections;

namespace HotelManagement.Rooms;

// One job per booking. Room Readied names a room, not a job, so it cleans whichever of that room's jobs need
// cleaning: a lookup, done for a whole batch of events at once (marten-advanced-dynamic-consistency-boundary,
// "Read models when nothing belongs to a stream")
public class CleaningScheduleProjection : IProjection
{
    public const string Scheduled = "Scheduled";
    public const string NeedsCleaning = "Needs cleaning";
    public const string Clean = "Clean";

    public async Task ApplyAsync(IDocumentOperations operations, IReadOnlyList<IEvent> events, CancellationToken cancellation)
    {
        var bookingIds = events.Select(x => x.Data switch
        {
            RoomBooked e => e.BookingId.Value,
            CheckedOut e => e.BookingId.Value,
            _ => Guid.Empty
        }).Where(x => x != Guid.Empty).Distinct().ToArray();

        var rooms = events.Select(x => x.Data).OfType<RoomReadied>().Select(x => x.RoomNumber).Distinct().ToArray();

        // The jobs the batch's bookings name, and the jobs waiting to be cleaned: one round trip
        var jobs = new Dictionary<Guid, CleaningSchedule>();
        if (bookingIds.Length > 0 || rooms.Length > 0)
        {
            var batch = operations.CreateBatchQuery();
            var ofBookings = bookingIds.Length > 0 ? batch.LoadMany<CleaningSchedule>().ById(bookingIds) : null;
            var dirty = rooms.Length > 0
                ? batch.Query<CleaningSchedule>().Where(x => x.CleaningStatus == NeedsCleaning).ToList()
                : null;
            await batch.Execute(cancellation);

            if (ofBookings is not null) foreach (var job in await ofBookings) jobs[job.Id] = job;
            if (dirty is not null) foreach (var job in (await dirty).Where(x => rooms.Contains(x.RoomNumber))) jobs.TryAdd(job.Id, job);
        }

        var changed = new HashSet<Guid>();
        foreach (var @event in events)
        {
            switch (@event.Data)
            {
                case RoomBooked e:
                    jobs[e.BookingId.Value] = new CleaningSchedule
                    {
                        Id = e.BookingId.Value, RoomNumber = e.RoomNumber, GuestCheckOut = e.CheckOut, CleaningStatus = Scheduled
                    };
                    changed.Add(e.BookingId.Value);
                    break;

                case CheckedOut e when jobs.TryGetValue(e.BookingId.Value, out var job):
                    job.CleaningStatus = NeedsCleaning;
                    changed.Add(job.Id);
                    break;

                case RoomReadied e:
                    foreach (var job in jobs.Values.Where(x => x.RoomNumber == e.RoomNumber && x.CleaningStatus == NeedsCleaning))
                    {
                        job.CleaningStatus = Clean;
                        changed.Add(job.Id);
                    }
                    break;
            }
        }

        foreach (var id in changed) operations.Store(jobs[id]);
    }
}
