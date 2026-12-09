using HotelManagement.Guests;
using HotelManagement.Infrastructure;
using HotelManagement.Rooms;
using HotelManagement.Stays;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Marten;
using Microsoft.AspNetCore.Mvc;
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

/// <summary>What the Booking Screen gets back: the booking's id, which the guest checks in with.</summary>
public record BookingConfirmation(Guid BookingId, decimal TotalCost, decimal HoldAmount);

#region sample_hotel_booking_decision

/// <summary>
/// The state Book Room decides on, from two branches of one boundary: the room's history (added, booked, checked out)
/// and the guest's registration.
/// </summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class BookingDecision
{
    private readonly Dictionary<Guid, (DateOnly CheckIn, DateOnly CheckOut)> _bookings = new();

    public bool RoomExists { get; private set; }
    public decimal NightlyRate { get; private set; }
    public bool GuestRegistered { get; private set; }

    public void Apply(RoomAdded e)
    {
        RoomExists = true;
        NightlyRate = e.NightlyRate;
    }

    public void Apply(Registered e) => GuestRegistered = true;

    public void Apply(RoomBooked e) => _bookings[e.BookingId] = (e.CheckIn, e.CheckOut);

    // A booking that has been checked out no longer holds its room
    public void Apply(CheckedOut e) => _bookings.Remove(e.BookingId);

    /// <summary>Half-open ranges: a stay may arrive on the day another leaves.</summary>
    public bool IsTaken(DateOnly checkIn, DateOnly checkOut)
        => _bookings.Values.Any(b => b.CheckIn < checkOut && checkIn < b.CheckOut);
}

#endregion

#region sample_hotel_book_room_endpoint

public static class BookRoomEndpoint
{
    public static EventTagQuery Load(BookRoom command) => Boundary(command.RoomNumber, command.Email);

    public static EventTagQuery Boundary(int roomNumber, string email)
        => EventTagQuery.For(new RoomNumber(roomNumber)).AndEventsOfType<RoomAdded, RoomBooked, CheckedOut>()
            .Or(new GuestEmail(email)).AndEventsOfType<Registered>();

    // Six of the seven refusals, in the model's order. The seventh, a declined card, needs the gateway, so it is the
    // endpoint's: the gateway is asked only about a booking that is otherwise valid
    public static ProblemDetails Validate(BookRoom command, IEventBoundary<BookingDecision> boundary, TimeProvider time)
    {
        var decision = boundary.Aggregate;
        var today = time.Today();

        if (decision is not { RoomExists: true }) return Refusals.RoomNotFound.ToProblem();
        if (!decision.GuestRegistered) return Refusals.GuestNotRegistered.ToProblem();
        if (command.CheckOut <= command.CheckIn) return Refusals.InvalidStayDates.ToProblem();
        if (command.CheckIn < today) return Refusals.StayInPast.ToProblem();
        if (command.CheckOut > today.AddDays(HotelPolicy.BookingHorizonDays)) return Refusals.BookingWindowExceeded.ToProblem();
        if (decision.IsTaken(command.CheckIn, command.CheckOut)) return Refusals.RoomUnavailable.ToProblem();

        return WolverineContinue.NoProblems;
    }

    /// <summary>
    /// Prices the stay, holds 75% of it on the card, and books it. The answer depends on the gateway's reply, so this
    /// endpoint returns an IResult, and it saves the boundary itself: if the room was taken between the hold and the
    /// save, the booking fails as room-unavailable and the hold must be voided, which only this method knows to do.
    /// </summary>
    [WolverinePost("/api/bookings")]
    public static async Task<IResult> Post(
        BookRoom command,
        [DcbModel] IEventBoundary<BookingDecision> boundary,
        IPaymentGateway gateway,
        IDocumentSession session,
        TimeProvider time,
        CancellationToken cancellation)
    {
        var nightlyRate = boundary.Aggregate!.NightlyRate;
        var totalCost = nightlyRate * HotelPolicy.NightsBetween(command.CheckIn, command.CheckOut);
        var holdAmount = Math.Round(totalCost * HotelPolicy.HoldShare, 2, MidpointRounding.AwayFromZero);

        var hold = await gateway.AuthorizeHoldAsync(command.CardToken, holdAmount, cancellation);
        if (!hold.Approved) return Refusals.CardDeclined.ToResult();

        var booked = new RoomBooked(Guid.CreateVersion7(), command.RoomNumber, command.Email, command.CheckIn, command.CheckOut,
            command.CardToken, nightlyRate, totalCost, holdAmount, hold.AuthorizationId!, time.GetUtcNow());
        boundary.AppendOne(booked);

        try
        {
            await session.SaveChangesAsync(cancellation);
        }
        catch (DcbConcurrencyException)
        {
            // Somebody else's booking (or checkout) of this room landed inside the boundary after it was read. Nothing
            // was written; release the money held for a stay the guest doesn't have
            session.EjectAllPendingChanges();
            await gateway.VoidHoldAsync(hold.AuthorizationId!, cancellation);
            return Refusals.RoomUnavailable.ToResult();
        }

        return Results.Created($"/api/bookings/{booked.BookingId}", new BookingConfirmation(booked.BookingId, totalCost, holdAmount));
    }
}

#endregion
