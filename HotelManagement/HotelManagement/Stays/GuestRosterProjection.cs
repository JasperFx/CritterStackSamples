using HotelManagement.Infrastructure;
using JasperFx.Events;
using Marten;
using Marten.Events.Projections;

namespace HotelManagement.Stays;

// One row per checked-in booking. A guest leaving or arriving is matched by email, so it applies to every row of that
// guest: a lookup, done a batch at a time (marten-advanced-dynamic-consistency-boundary)
public class GuestRosterProjection(HotelSettings hotel) : IProjection
{
    public GuestRosterProjection() : this(new HotelSettings()) { }

    public async Task ApplyAsync(IDocumentOperations operations, IReadOnlyList<IEvent> events, CancellationToken cancellation)
    {
        var emails = events.Select(x => x.Data switch
        {
            GuestLeftHotel e => e.Email.Value,
            GuestArrivedAtHotel e => e.Email.Value,
            _ => null
        }).OfType<string>().Distinct().ToArray();
        var bookingIds = events.Select(x => x.Data).OfType<CheckedOut>().Select(x => x.BookingId.Value).ToArray();

        // The rows of the guests who came or went, and of the bookings checked out: one round trip. GuestEmail is
        // stored as its bare string (its JsonConverter), so LINQ can't filter on it; the roster is the checked-in guests
        var rows = new Dictionary<Guid, GuestRoster>();
        if (emails.Length > 0 || bookingIds.Length > 0)
        {
            var batch = operations.CreateBatchQuery();
            var everyone = emails.Length > 0 ? batch.Query<GuestRoster>().ToList() : null;
            var ofBookings = bookingIds.Length > 0 ? batch.LoadMany<GuestRoster>().ById(bookingIds) : null;
            await batch.Execute(cancellation);

            if (everyone is not null) foreach (var row in (await everyone).Where(x => emails.Contains(x.Email.Value))) rows[row.Id] = row;
            if (ofBookings is not null) foreach (var row in await ofBookings) rows[row.Id] = row;
        }

        var changed = new HashSet<Guid>();
        var removed = new HashSet<Guid>();
        foreach (var @event in events)
        {
            switch (@event.Data)
            {
                case CheckedIn e:
                    // Expected out by the hotel's checkout time on the booking's checkout date
                    var checkOutBy = new HotelClock(TimeProvider.System, Microsoft.Extensions.Options.Options.Create(hotel))
                        .CheckOutBy(e.CheckOut);
                    rows[e.BookingId.Value] = new GuestRoster
                    {
                        Id = e.BookingId.Value, Email = e.Email, GuestName = e.GuestName, RoomNumber = e.RoomNumber,
                        CheckedInAt = e.CheckedInAt, CheckOutBy = checkOutBy, IsPresent = true
                    };
                    changed.Add(e.BookingId.Value);
                    removed.Remove(e.BookingId.Value);
                    break;

                case GuestLeftHotel e:
                    foreach (var row in rows.Values.Where(x => x.Email == e.Email)) { row.IsPresent = false; changed.Add(row.Id); }
                    break;

                case GuestArrivedAtHotel e:
                    foreach (var row in rows.Values.Where(x => x.Email == e.Email)) { row.IsPresent = true; changed.Add(row.Id); }
                    break;

                case CheckedOut e:
                    rows.Remove(e.BookingId.Value);
                    changed.Remove(e.BookingId.Value);
                    removed.Add(e.BookingId.Value);
                    break;
            }
        }

        foreach (var id in changed) operations.Store(rows[id]);
        foreach (var id in removed) operations.Delete<GuestRoster>(id);
    }
}
