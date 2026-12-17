using HotelManagement.Bookings;
using HotelManagement.Contracts;
using HotelManagement.Guests;
using HotelManagement.Infrastructure;
using HotelManagement.Rooms;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

public record CheckIn(BookingId BookingId, GuestEmail Email, RoomNumber RoomNumber);

public record CheckedIn(
    [property: DcbTag] BookingId BookingId,
    [property: DcbTag] GuestEmail Email,
    string GuestName,
    RoomNumber RoomNumber,
    DateOnly CheckOut,
    DateTimeOffset CheckedInAt);

public static class CheckInEndpoint
{
    // Three branches: the booking, the guest's registration, the room's cleaning
    public static EventTagQuery Load(CheckIn command)
        => EventTagQuery
            .For(command.BookingId).AndEventsOfType<RoomBooked, CheckedIn>()
            .Or(command.Email).AndEventsOfType<Registered>()
            .Or(command.RoomNumber).AndEventsOfType<CheckedOut, RoomReadied>();

    public static ProblemDetails Validate(CheckIn command, CheckInDecision? decision, HotelClock clock)
    {
        // One answer for all three, so nobody learns that a booking exists without knowing its email
        if (decision?.Booking is not { } booking || booking.Email != command.Email || booking.RoomNumber != command.RoomNumber)
            return Refusal.BadRequest("booking-not-found", "No booking matches that id and email");
        if (decision.CheckedIn)
            return Refusal.BadRequest("already-checked-in", "This booking has already been checked in");
        if (clock.Today < booking.CheckIn)
            return Refusal.BadRequest("too-early-to-check-in", "Check-in opens on the first day of the stay");
        if (clock.Today >= booking.CheckOut)
            return Refusal.BadRequest("stay-ended", "This stay has already ended");
        if (decision.RoomNeedsCleaning)
            return Refusal.BadRequest("room-not-ready", "This room is still being cleaned");

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/check-ins")]
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static (EventsToAppend, OutgoingMessages) Post(CheckIn command, [DcbModel] CheckInDecision decision, TimeProvider time)
    {
        var booking = decision.Booking!;
        var checkedIn = new CheckedIn(command.BookingId, command.Email, decision.GuestName, booking.RoomNumber,
            booking.CheckOut, time.GetUtcNow());

        return ([checkedIn],
            [new GuestCheckedInV1(command.BookingId.Value, booking.RoomNumber.Value, command.Email.Value, checkedIn.CheckedInAt)]);
    }
}
