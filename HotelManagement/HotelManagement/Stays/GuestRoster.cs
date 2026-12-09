using HotelManagement.Infrastructure;
using JasperFx;
using JasperFx.Events;
using Marten;
using Marten.Events.Projections;
using Wolverine.Http;

namespace HotelManagement.Stays;

/// <summary>One checked-in booking: who is staying, and whether they are at the hotel right now.</summary>
public class GuestRoster
{
    [Identity] public Guid BookingId { get; set; }
    public string Email { get; set; } = "";
    public string GuestName { get; set; } = "";
    public int RoomNumber { get; set; }
    public DateTimeOffset CheckedInAt { get; set; }
    public DateTimeOffset CheckOutBy { get; set; }
    public bool IsPresent { get; set; }
}

/// <summary>
/// A row per checked-in booking. Guest Left Hotel and Guest Arrived at Hotel name a guest, not a booking, and apply to
/// every row of that guest, so this projection works a batch at a time over the rows the batch can touch.
/// </summary>
public class GuestRosterProjection : IProjection
{
    public async Task ApplyAsync(IDocumentOperations ops, IReadOnlyList<IEvent> events, CancellationToken cancellation)
    {
        var bookings = events.Select(x => x.Data switch
        {
            CheckedIn e => e.BookingId,
            CheckedOut e => e.BookingId,
            _ => Guid.Empty
        }).Where(x => x != Guid.Empty).Distinct().ToArray();

        var emails = events.Select(x => x.Data switch
        {
            GuestLeftHotel e => e.Email,
            GuestArrivedAtHotel e => e.Email,
            _ => null
        }).OfType<string>().Distinct().ToArray();

        var rows = new Dictionary<Guid, GuestRoster>();
        foreach (var row in await ops.LoadManyAsync<GuestRoster>(cancellation, bookings)) rows[row.BookingId] = row;
        if (emails.Length > 0)
        {
            foreach (var row in await ops.Query<GuestRoster>().Where(x => x.Email.In(emails)).ToListAsync(cancellation))
                rows.TryAdd(row.BookingId, row);
        }

        var changed = new HashSet<Guid>();
        var removed = new HashSet<Guid>();

        foreach (var @event in events)
        {
            switch (@event.Data)
            {
                // At the hotel: they checked in at the front desk
                case CheckedIn e:
                    rows[e.BookingId] = new GuestRoster
                    {
                        BookingId = e.BookingId,
                        Email = e.Email,
                        GuestName = e.GuestName,
                        RoomNumber = e.RoomNumber,
                        CheckedInAt = e.CheckedInAt,
                        CheckOutBy = HotelPolicy.CheckOutBy(e.CheckOut),
                        IsPresent = true
                    };
                    changed.Add(e.BookingId);
                    removed.Remove(e.BookingId);
                    break;

                case GuestLeftHotel e:
                    present(e.Email, false);
                    break;

                case GuestArrivedAtHotel e:
                    present(e.Email, true);
                    break;

                case CheckedOut e:
                    rows.Remove(e.BookingId);
                    changed.Remove(e.BookingId);
                    removed.Add(e.BookingId);
                    break;
            }
        }

        foreach (var id in removed) ops.Delete<GuestRoster>(id);
        foreach (var id in changed) ops.Store(rows[id]);

        void present(string email, bool isPresent)
        {
            foreach (var row in rows.Values.Where(x => x.Email == email))
            {
                row.IsPresent = isPresent;
                changed.Add(row.BookingId);
            }
        }
    }
}

public static class GuestRosterEndpoint
{
    [WolverineGet("/api/guest-roster")]
    public static Task<IReadOnlyList<GuestRoster>> Get(IQuerySession session, CancellationToken cancellation)
        => session.Query<GuestRoster>().OrderBy(x => x.RoomNumber).ToListAsync(cancellation);
}
