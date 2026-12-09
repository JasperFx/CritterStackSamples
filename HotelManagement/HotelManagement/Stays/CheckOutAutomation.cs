using JasperFx.Events.EventModeling;
using HotelManagement.Infrastructure;
using JasperFx.Events.Tags;
using Marten;
using Wolverine;
using Wolverine.Persistence;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

/// <summary>The Check-out Automation looks at one Guest Roster row.</summary>
public record ReviewGuestRosterRow(Guid BookingId);

/// <summary>Check out a guest who has left after their stay ended.</summary>
public record CheckOutDepartedGuest(Guid BookingId, string Email);

#region sample_hotel_check_out_automation

/// <summary>
/// The Check-out Automation. Its todo list is the Guest Roster: a row is due when the guest is away and it is at least
/// an hour past the row's checkOutBy. It looks at a row at two moments: when the row changes (Guest Left Hotel, through
/// Marten's event forwarding), and an hour after checkOutBy, on a timer it sets when the guest checks in.
/// </summary>
public static class CheckOutAutomationHandler
{
    // One row. Gone from the roster means checked out already: nothing to do
    public static CheckOutDepartedGuest? Handle(ReviewGuestRosterRow review,
        [Entity(nameof(ReviewGuestRosterRow.BookingId), Required = false)] GuestRoster? row, TimeProvider time)
    {
        if (row is null || row.IsPresent) return null;

        return time.GetUtcNow() >= row.CheckOutBy + HotelPolicy.DepartedGuestGrace
            ? new CheckOutDepartedGuest(row.BookingId, row.Email)
            : null;
    }
}

/// <summary>The timer. Nothing in the domain says the deadline has come, and nothing needs to: the row carries checkOutBy.</summary>
public static class CheckOutTimerHandler
{
    public static ScheduledMessage<ReviewGuestRosterRow> Handle(CheckedIn e)
        => new ReviewGuestRosterRow(e.BookingId).ScheduledAt(HotelPolicy.CheckOutBy(e.CheckOut) + HotelPolicy.DepartedGuestGrace);
}

/// <summary>A departure changes every roster row of that guest, so the automation looks at each of them.</summary>
public static class GuestDepartedHandler
{
    public static async Task<IReadOnlyList<GuestRoster>> LoadAsync(GuestLeftHotel e, IQuerySession session, CancellationToken cancellation)
        => await session.Query<GuestRoster>().Where(x => x.Email == e.Email).ToListAsync(cancellation);

    public static IEnumerable<ReviewGuestRosterRow> Handle(GuestLeftHotel e, IReadOnlyList<GuestRoster> rows)
        => rows.Select(x => new ReviewGuestRosterRow(x.BookingId));
}

#endregion

/// <summary>
/// The state Check Out Departed Guest decides on, from the events rather than the roster: the guest may have come back
/// since the roster was read. The booking's check-in and checkout, and where the guest is.
/// </summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class DepartedGuestDecision
{
    private readonly Dictionary<Guid, CheckedIn> _stays = new();

    public bool CheckedOut { get; private set; }
    public bool AtTheHotel { get; private set; }

    /// <summary>The booking's own check-in, which the booking branch selects.</summary>
    public CheckedIn? StayFor(Guid bookingId) => _stays.GetValueOrDefault(bookingId);

    // The email branch selects the guest's other check-ins too: any check-in starts the guest at the hotel
    public void Apply(CheckedIn e)
    {
        _stays[e.BookingId] = e;
        AtTheHotel = true;
    }

    // Only the booking branch reads Checked Out, so this is the booking's own
    public void Apply(CheckedOut e) => CheckedOut = true;
    public void Apply(GuestLeftHotel e) => AtTheHotel = false;
    public void Apply(GuestArrivedAtHotel e) => AtTheHotel = true;
}

// A command the automation issues, so the Event Model's slice is a Command, not the Automation Wolverine would guess
[SlicePattern(SlicePattern.Command)]
public static class CheckOutDepartedGuestHandler
{
    public static EventTagQuery Load(CheckOutDepartedGuest command)
        => EventTagQuery.For(new BookingId(command.BookingId)).AndEventsOfType<CheckedIn, CheckedOut>()
            .Or(new GuestEmail(command.Email)).AndEventsOfType<CheckedIn, GuestLeftHotel, GuestArrivedAtHotel>();

    // An automation that repeats itself, or races the guest, is normal: three cases emit nothing and fail nothing
    public static IEnumerable<object> Handle(CheckOutDepartedGuest command, [DcbModel] DepartedGuestDecision? decision, TimeProvider time)
    {
        var now = time.GetUtcNow();
        if (decision?.StayFor(command.BookingId) is not { } stay) throw Refusals.NotCheckedIn.ToException();

        if (decision.CheckedOut || decision.AtTheHotel) yield break;
        if (now < HotelPolicy.CheckOutBy(stay.CheckOut) + HotelPolicy.DepartedGuestGrace) yield break;

        yield return new CheckedOut(command.BookingId, stay.RoomNumber, command.Email, stay.CheckOut, now);
    }
}
