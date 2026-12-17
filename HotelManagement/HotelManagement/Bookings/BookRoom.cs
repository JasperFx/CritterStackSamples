using HotelManagement.Contracts;
using HotelManagement.Guests;
using HotelManagement.Infrastructure;
using HotelManagement.Rooms;
using HotelManagement.Stays;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Bookings;

public record BookRoom(GuestEmail Email, RoomNumber RoomNumber, DateOnly CheckIn, DateOnly CheckOut, string CardToken);

public record RoomBooked(
    [property: DcbTag] BookingId BookingId,
    [property: DcbTag] RoomNumber RoomNumber,
    GuestEmail Email,
    DateOnly CheckIn,
    DateOnly CheckOut,
    string CardToken,
    decimal NightlyRate,
    decimal TotalCost,
    decimal HoldAmount,
    string AuthorizationId,
    DateTimeOffset BookedAt);

// Releases Book Room's card hold when its save loses the race for the room
public record VoidCardHold(string AuthorizationId);

public static class BookRoomEndpoint
{
    // Two branches: the room's history by its number, the guest's registration by email
    public static EventTagQuery Load(BookRoom command)
        => EventTagQuery
            .For(command.RoomNumber).AndEventsOfType<RoomAdded, RoomBooked, CheckedOut>()
            .Or(command.Email).AndEventsOfType<Registered>();

    // Howard's seven refusals, in his order, the first that applies (Jeremy, round 8). The card comes last, from
    // PlaceCardHold below, so the gateway is asked only about a booking that is otherwise valid
    public static ProblemDetails Validate(BookRoom command, BookRoomDecision? decision, HotelClock clock)
    {
        if (decision is not { RoomExists: true })
            return Refusal.BadRequest("room-not-found", "No room with that number exists");
        if (!decision.GuestRegistered)
            return Refusal.BadRequest("guest-not-registered", "No guest is registered with that email");
        if (command.CheckOut <= command.CheckIn)
            return Refusal.BadRequest("invalid-stay-dates", "Check-out must be after check-in");
        if (command.CheckIn < clock.Today)
            return Refusal.BadRequest("stay-in-past", "Past nights can't be booked");
        if (command.CheckOut > clock.Today.AddDays(clock.Settings.BookingWindowDays))
            return Refusal.BadRequest("booking-window-exceeded", "Bookings can be made up to 180 days ahead");
        if (decision.Overlaps(command.CheckIn, command.CheckOut))
            return Refusal.BadRequest("room-unavailable", "Room is not available for the requested dates");

        return WolverineContinue.NoProblems;
    }

    // Jeremy, round 2: the hold is a step before the decision. The card is secured for 75% of the stay's cost
    [WolverineBefore]
    public static Task<HoldReply> PlaceCardHold(BookRoom command, BookRoomDecision decision, IPaymentGateway gateway,
        CancellationToken cancellation)
        => gateway.AuthorizeHold(command.CardToken, decision.HoldFor(command.CheckIn, command.CheckOut), cancellation);

    [WolverineBefore]
    public static ProblemDetails RefuseADeclinedCard(HoldReply hold)
        => hold.Approved
            ? WolverineContinue.NoProblems
            : Refusal.BadRequest("card-declined", "The card was declined");

    // The decision itself, a pure function of what was read and the hold that was placed
    [WolverinePost("/api/bookings")]
    public static (CreationResponse<Guid>, EventsToAppend, OutgoingMessages) Post(BookRoom command,
        [DcbModel] BookRoomDecision decision, HoldReply hold, TimeProvider time)
    {
        var bookingId = BookingId.New();
        var totalCost = decision.CostOf(command.CheckIn, command.CheckOut);
        var booked = new RoomBooked(bookingId, command.RoomNumber, command.Email, command.CheckIn, command.CheckOut,
            command.CardToken, decision.NightlyRate, totalCost, decision.HoldFor(command.CheckIn, command.CheckOut),
            hold.AuthorizationId!, time.GetUtcNow());

        var integration = new RoomBookedV1(bookingId.Value, command.RoomNumber.Value, command.Email.Value, command.CheckIn,
            command.CheckOut, totalCost, booked.BookedAt);

        return (new CreationResponse<Guid>($"/api/folios/{bookingId.Value}", bookingId.Value), [booked], [integration]);
    }

    // The room was taken between the hold and the save: the booking fails as room-unavailable, and the hold is
    // voided so the guest's card isn't left holding money for a stay they don't have (Jeremy, rounds 6 and 7: no
    // retry, a 409, and the void goes out as a durable message)
    public static (ProblemDetails, OutgoingMessages) OnCommitFailed(DcbConcurrencyException _, HoldReply hold)
        => (Refusal.Conflict("room-unavailable", "Room is not available for the requested dates"),
            [new VoidCardHold(hold.AuthorizationId!)]);
}

public static class VoidCardHoldHandler
{
    public static async Task Handle(VoidCardHold command, IPaymentGateway gateway, CancellationToken cancellation)
    {
        var reply = await gateway.VoidHold(command.AuthorizationId, cancellation);
        if (!reply.Approved) throw new InvalidOperationException($"The payment gateway would not void hold {command.AuthorizationId}");
    }
}
