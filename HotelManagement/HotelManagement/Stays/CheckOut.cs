using HotelManagement.Bookings;
using HotelManagement.Infrastructure;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

/// <summary>A guest checks out on the Check-out Screen.</summary>
public record CheckOut(Guid BookingId, string Email);

/// <summary>
/// A booking was checked out, by the guest or by the Check-out Automation. Carries the booking's CheckOut date so an
/// early checkout gives back the nights left. Tagged with the booking, the room and the guest's email.
/// </summary>
public record CheckedOut(Guid BookingId, int RoomNumber, string Email, DateOnly CheckOut, DateTimeOffset CheckedOutAt);

/// <summary>The state Check Out decides on: the booking, and whether it has been checked in and out.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class CheckOutDecision
{
    public RoomBooked? Booking { get; private set; }
    public bool CheckedIn { get; private set; }
    public bool CheckedOut { get; private set; }

    public void Apply(RoomBooked e) => Booking = e;
    public void Apply(CheckedIn e) => CheckedIn = true;
    public void Apply(CheckedOut e) => CheckedOut = true;
}

public static class CheckOutEndpoint
{
    public static EventTagQuery Load(CheckOut command)
        => EventTagQuery.For(new BookingId(command.BookingId)).AndEventsOfType<RoomBooked, CheckedIn, CheckedOut>();

    public static ProblemDetails Validate(CheckOut command, CheckOutDecision? decision)
    {
        if (decision?.Booking is not { } booking || booking.Email != command.Email) return Refusals.BookingNotFound.ToProblem();
        if (!decision.CheckedIn) return Refusals.NotCheckedIn.ToProblem();
        if (decision.CheckedOut) return Refusals.AlreadyCheckedOut.ToProblem();

        return WolverineContinue.NoProblems;
    }

    // Any time during the stay, early included
    [WolverinePost("/api/check-outs")]
    [EmptyResponse]
    public static CheckedOut Post(CheckOut command, [DcbModel] CheckOutDecision decision, TimeProvider time)
        => new(command.BookingId, decision.Booking!.RoomNumber, command.Email, decision.Booking.CheckOut, time.GetUtcNow());
}
