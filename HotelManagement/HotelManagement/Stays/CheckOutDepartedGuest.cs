using HotelManagement.Contracts;
using HotelManagement.Infrastructure;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

public record CheckOutDepartedGuest(BookingId BookingId, GuestEmail Email);

public static class CheckOutDepartedGuestHandler
{
    // The booking's check-in and checkout, and where the guest is now: they may have come back since the roster was read
    public static EventTagQuery Load(CheckOutDepartedGuest command)
        => EventTagQuery
            .For(command.BookingId).AndEventsOfType<CheckedIn, CheckedOut>()
            .Or(command.Email).AndEventsOfType<CheckedIn, GuestLeftHotel, GuestArrivedAtHotel>();

    // Only the automation issues this, so "not checked in" records nothing rather than failing, like the three cases
    // where repeating itself or racing the guest is normal: already checked out, back at the hotel, not yet 11:00
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static (EventsToAppend, OutgoingMessages) Handle(CheckOutDepartedGuest command,
        [DcbModel] CheckOutDepartedGuestDecision? decision, HotelClock clock, ILogger<CheckOutDepartedGuest> logger)
    {
        if (decision?.StayOf(command.BookingId) is not { } stay)
        {
            logger.LogDebug("Booking {BookingId} was never checked in: nothing to check out", command.BookingId);
            return ([], []);
        }

        if (stay.CheckedOut || decision.AtTheHotel) return ([], []);
        if (clock.Now < clock.CheckOutBy(stay.CheckOut) + CheckOutAutomationHandler.Grace) return ([], []);

        var checkedOut = new CheckedOut(command.BookingId, stay.RoomNumber, command.Email, stay.CheckOut, clock.Now);
        return ([checkedOut],
            [new GuestCheckedOutV1(command.BookingId.Value, stay.RoomNumber.Value, command.Email.Value, checkedOut.CheckedOutAt)]);
    }
}
