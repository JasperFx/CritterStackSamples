using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Bookings;

/// <summary>A guest books a room for the half-open stay [CheckIn, CheckOut).</summary>
public record BookRoom(string Email, int RoomNumber, DateOnly CheckIn, DateOnly CheckOut, string CardToken);

/// <summary>
/// A room was booked, and 75% of the stay's cost is held on the card. Book Room assigns BookingId and BookedAt.
/// Tagged with the booking and the room.
/// </summary>
public record RoomBooked(
    Guid BookingId,
    int RoomNumber,
    string Email,
    DateOnly CheckIn,
    DateOnly CheckOut,
    string CardToken,
    decimal NightlyRate,
    decimal TotalCost,
    decimal HoldAmount,
    string AuthorizationId,
    DateTimeOffset BookedAt);

/// <summary>The state Book Room decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class BookingDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(RoomBooked e)
    {
        // TODO: fold RoomBooked into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'BookRoom'.
// It is yours now: the scaffold never writes to this class again.
public static class BookRoomEndpoint
{
    public static ProblemDetails Validate(BookRoom command)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var noRoomWithThatNumberExists = false;   // TODO: when is "No room with that number exists" true?
        if (noRoomWithThatNumberExists) return new ProblemDetails { Detail = "No room with that number exists", Status = 400 };
        var noGuestIsRegisteredWithThatEmail = false;   // TODO: when is "No guest is registered with that email" true?
        if (noGuestIsRegisteredWithThatEmail) return new ProblemDetails { Detail = "No guest is registered with that email", Status = 400 };
        var checkOutMustBeAfterCheckIn = false;   // TODO: when is "Check-out must be after check-in" true?
        if (checkOutMustBeAfterCheckIn) return new ProblemDetails { Detail = "Check-out must be after check-in", Status = 400 };
        var pastNightsCanTBeBooked = false;   // TODO: when is "Past nights can't be booked" true?
        if (pastNightsCanTBeBooked) return new ProblemDetails { Detail = "Past nights can't be booked", Status = 400 };
        var bookingsCanBeMadeUpTo180DaysAhead = false;   // TODO: when is "Bookings can be made up to 180 days ahead" true?
        if (bookingsCanBeMadeUpTo180DaysAhead) return new ProblemDetails { Detail = "Bookings can be made up to 180 days ahead", Status = 400 };
        var roomIsNotAvailableForTheRequestedDates = false;   // TODO: when is "Room is not available for the requested dates" true?
        if (roomIsNotAvailableForTheRequestedDates) return new ProblemDetails { Detail = "Room is not available for the requested dates", Status = 400 };
        var theCardWasDeclined = false;   // TODO: when is "The card was declined" true?
        if (theCardWasDeclined) return new ProblemDetails { Detail = "The card was declined", Status = 400 };
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/book-room")]
    [EmptyResponse]
    public static EventTagQuery Load(BookRoom command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags BookRoom reads");
    }

    public static RoomBooked Post(BookRoom command, [DcbModel] BookingDecision bookingDecision)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new RoomBooked(...);   // appended through the BookingDecision boundary
        throw new NotImplementedException("TODO: BookRoom");
    }
}
