using HotelManagement.Infrastructure;
using Marten;
using Wolverine;

namespace HotelManagement.Stays;

// The Check-out Automation looks at a roster row at two moments (Jeremy, round 3: a timer per stay). Check-in sets the
// timer for an hour after checkOutBy; a guest leaving looks at each of their rows already past due. The command
// decides from the events, so a look that comes too early, or twice, changes nothing
public static class CheckOutAutomationHandler
{
    public static readonly TimeSpan Grace = TimeSpan.FromHours(1);

    public static ScheduledMessage<CheckOutDepartedGuest> Handle(CheckedIn checkedIn, HotelClock clock)
        => new CheckOutDepartedGuest(checkedIn.BookingId, checkedIn.Email)
            .ScheduledAt(clock.CheckOutBy(checkedIn.CheckOut) + Grace);

    public static async Task<IEnumerable<CheckOutDepartedGuest>> Handle(GuestLeftHotel left, IQuerySession session,
        HotelClock clock, CancellationToken cancellation)
    {
        // GuestEmail is stored as a bare string (its JsonConverter), so LINQ can reach neither x.Email (a custom value
        // type) nor x.Email.Value (no such JSON member): the away guests are few, filter them here
        var away = await session.Query<GuestRoster>().Where(x => !x.IsPresent).ToListAsync(cancellation);
        return Due(away.Where(x => x.Email == left.Email), clock.Now)
            .Select(x => new CheckOutDepartedGuest(new BookingId(x.Id), x.Email));
    }

    // A row is due when the guest is away and it is at least an hour past checkOutBy
    public static IEnumerable<GuestRoster> Due(IEnumerable<GuestRoster> rows, DateTimeOffset now)
        => rows.Where(x => !x.IsPresent && now >= x.CheckOutBy + Grace);
}
