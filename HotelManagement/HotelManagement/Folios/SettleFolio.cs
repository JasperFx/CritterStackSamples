using JasperFx.Events.EventModeling;
using HotelManagement.Bookings;
using HotelManagement.Infrastructure;
using HotelManagement.Stays;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Wolverine.Attributes;
using Wolverine.Persistence;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Folios;

/// <summary>The Folio Settler looks at one folio.</summary>
public record ReviewFolioForSettlement(Guid BookingId);

/// <summary>Collect payment for a checked-out stay.</summary>
public record SettleFolio(Guid BookingId);

/// <summary>Payment was collected: the hold captured, any remainder charged. Tagged with the booking.</summary>
public record FolioSettled(Guid BookingId, int NightsCharged, decimal TotalCharges, decimal CapturedAmount, decimal ChargedAmount, decimal ReleasedAmount, DateTimeOffset SettledAt);

/// <summary>The gateway declined the capture or the charge. Staff follow up. Tagged with the booking.</summary>
public record FolioSettlementFailed(Guid BookingId, decimal CapturedAmount, string Reason, DateTimeOffset FailedAt);

/// <summary>The Folio Settler: after a checkout, settles each folio at Checked out.</summary>
[WolverineHandler]
public static class FolioSettler
{
    public static ReviewFolioForSettlement Handle(CheckedOut e) => new(e.BookingId);

    public static SettleFolio? Handle(ReviewFolioForSettlement review,
        [Entity(nameof(ReviewFolioForSettlement.BookingId), Required = false)] Folio? folio)
        => folio?.Status == Folio.CheckedOut ? new SettleFolio(review.BookingId) : null;
}

/// <summary>
/// The state Settle Folio decides on, from the events rather than the folio: the booking's price and hold, when the
/// guest checked out, and whether settlement has been tried.
/// </summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class SettlementDecision
{
    public RoomBooked? Booking { get; private set; }
    public DateTimeOffset? CheckedOutAt { get; private set; }
    public bool Attempted { get; private set; }

    public void Apply(RoomBooked e) => Booking = e;
    public void Apply(CheckedOut e) => CheckedOutAt = e.CheckedOutAt;
    public void Apply(FolioSettled e) => Attempted = true;
    public void Apply(FolioSettlementFailed e) => Attempted = true;

    /// <summary>The nights stayed: checkIn to the day of checkout, at least one and at most the nights booked.</summary>
    public int NightsStayed()
    {
        var booked = HotelPolicy.NightsBetween(Booking!.CheckIn, Booking.CheckOut);
        var stayed = HotelPolicy.NightsBetween(Booking.CheckIn, HotelPolicy.DateOf(CheckedOutAt!.Value));
        return Math.Clamp(stayed, 1, booked);
    }
}

#region sample_hotel_settle_folio_handler

// A command the automation issues, so the Event Model's slice is a Command, not the Automation Wolverine would guess
[SlicePattern(SlicePattern.Command)]
public static class SettleFolioHandler
{
    public static EventTagQuery Load(SettleFolio command)
        => EventTagQuery.For(new BookingId(command.BookingId))
            .AndEventsOfType<RoomBooked, CheckedOut, FolioSettled, FolioSettlementFailed>();

    /// <summary>
    /// Captures the hold for the smaller of the hold and the charges, then charges any remainder. Two request/reply
    /// calls whose answers decide which event is appended, so this handler appends through the boundary itself.
    /// A decline is recorded, not retried: retrying could repeat a charge against a card that keeps declining.
    /// </summary>
    public static async Task Handle(SettleFolio command, [DcbModel] IEventBoundary<SettlementDecision> boundary,
        IPaymentGateway gateway, TimeProvider time, CancellationToken cancellation)
    {
        var decision = boundary.Aggregate;
        if (decision is not { Booking: not null, CheckedOutAt: not null }) throw Refusals.NotCheckedOut.ToException();

        // Settled, or failed already: left alone
        if (decision.Attempted) return;

        var booking = decision.Booking;
        var nights = decision.NightsStayed();
        var totalCharges = nights * booking.NightlyRate;
        var captured = Math.Min(booking.HoldAmount, totalCharges);
        var remainder = totalCharges - captured;

        var capture = await gateway.CaptureHoldAsync(booking.AuthorizationId, captured, cancellation);
        if (!capture.Approved)
        {
            boundary.AppendOne(new FolioSettlementFailed(command.BookingId, 0m, capture.DeclineReason ?? "Declined", time.GetUtcNow()));
            return;
        }

        if (remainder > 0)
        {
            var charge = await gateway.ChargeCardAsync(booking.CardToken, remainder, cancellation);
            if (!charge.Approved)
            {
                boundary.AppendOne(new FolioSettlementFailed(command.BookingId, captured, charge.DeclineReason ?? "Declined", time.GetUtcNow()));
                return;
            }
        }

        boundary.AppendOne(new FolioSettled(command.BookingId, nights, totalCharges, captured, remainder,
            booking.HoldAmount - captured, time.GetUtcNow()));
    }
}

#endregion
