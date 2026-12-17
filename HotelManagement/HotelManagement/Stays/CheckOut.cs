using HotelManagement.Bookings;
using HotelManagement.Contracts;
using HotelManagement.Infrastructure;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

public record CheckOut(BookingId BookingId, GuestEmail Email);

public record CheckedOut(
    [property: DcbTag] BookingId BookingId,
    [property: DcbTag] RoomNumber RoomNumber,
    [property: DcbTag] GuestEmail Email,
    DateOnly CheckOut,
    DateTimeOffset CheckedOutAt);

public static class CheckOutEndpoint
{
    public static EventTagQuery Load(CheckOut command)
        => EventTagQuery.For(command.BookingId).AndEventsOfType<RoomBooked, CheckedIn, CheckedOut>();

    public static ProblemDetails Validate(CheckOut command, CheckOutDecision? decision)
    {
        if (decision?.Booking is not { } booking || booking.Email != command.Email)
            return Refusal.BadRequest("booking-not-found", "No booking matches that id and email");
        if (!decision.CheckedIn)
            return Refusal.BadRequest("not-checked-in", "This booking has not been checked in");
        if (decision.CheckedOut)
            return Refusal.BadRequest("already-checked-out", "This booking has already been checked out");

        return WolverineContinue.NoProblems;
    }

    // At any time during the stay, before the checkout date included: an early checkout
    [WolverinePost("/api/check-outs")]
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static (EventsToAppend, OutgoingMessages) Post(CheckOut command, [DcbModel] CheckOutDecision decision, TimeProvider time)
    {
        var booking = decision.Booking!;
        var checkedOut = new CheckedOut(command.BookingId, booking.RoomNumber, command.Email, booking.CheckOut, time.GetUtcNow());

        return ([checkedOut],
            [new GuestCheckedOutV1(command.BookingId.Value, booking.RoomNumber.Value, command.Email.Value, checkedOut.CheckedOutAt)]);
    }
}
