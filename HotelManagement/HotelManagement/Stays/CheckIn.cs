using HotelManagement.Bookings;
using HotelManagement.Guests;
using HotelManagement.Infrastructure;
using HotelManagement.Rooms;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

/// <summary>A guest checks in with their booking id and the email they booked with.</summary>
public record CheckIn(Guid BookingId, string Email, int RoomNumber);

/// <summary>A guest checked in. Tagged with the booking and the guest's email.</summary>
public record CheckedIn(Guid BookingId, string Email, string GuestName, int RoomNumber, DateOnly CheckOut, DateTimeOffset CheckedInAt);

/// <summary>
/// The state Check-in decides on, from three branches of one boundary: the booking, the guest, and the room.
/// </summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class CheckInDecision
{
    public RoomBooked? Booking { get; private set; }
    public bool CheckedIn { get; private set; }
    public string GuestName { get; private set; } = "";

    /// <summary>Checked out since it was last readied. A room never checked out needs no cleaning.</summary>
    public bool RoomNeedsCleaning { get; private set; }

    public void Apply(RoomBooked e) => Booking = e;
    public void Apply(CheckedIn e) => CheckedIn = true;
    public void Apply(Registered e) => GuestName = e.Name;
    public void Apply(CheckedOut e) => RoomNeedsCleaning = true;
    public void Apply(RoomReadied e) => RoomNeedsCleaning = false;
}

public static class CheckInEndpoint
{
    public static EventTagQuery Load(CheckIn command) => Boundary(command.BookingId, command.Email, command.RoomNumber);

    public static EventTagQuery Boundary(Guid bookingId, string email, int roomNumber)
        => EventTagQuery.For(new BookingId(bookingId)).AndEventsOfType<RoomBooked, CheckedIn>()
            .Or(new GuestEmail(email)).AndEventsOfType<Registered>()
            .Or(new RoomNumber(roomNumber)).AndEventsOfType<CheckedOut, RoomReadied>();

    public static ProblemDetails Validate(CheckIn command, CheckInDecision? decision, TimeProvider time)
    {
        // The same answer for a booking that doesn't exist, an email or a room that isn't the booking's: nobody
        // learns that a booking exists without knowing its email
        if (decision?.Booking is not { } booking || booking.Email != command.Email || booking.RoomNumber != command.RoomNumber)
            return Refusals.BookingNotFound.ToProblem();

        var today = time.Today();
        if (decision.CheckedIn) return Refusals.AlreadyCheckedIn.ToProblem();
        if (today < booking.CheckIn) return Refusals.TooEarlyToCheckIn.ToProblem();
        if (today >= booking.CheckOut) return Refusals.StayEnded.ToProblem();
        if (decision.RoomNeedsCleaning) return Refusals.RoomNotReady.ToProblem();

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/check-ins")]
    [EmptyResponse]
    public static CheckedIn Post(CheckIn command, [DcbModel] CheckInDecision decision, TimeProvider time)
        => new(command.BookingId, command.Email, decision.GuestName, decision.Booking!.RoomNumber, decision.Booking.CheckOut, time.GetUtcNow());
}
