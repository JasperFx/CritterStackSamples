using HotelManagement.Bookings;
using HotelManagement.Contracts;
using HotelManagement.Infrastructure;
using HotelManagement.Stays;
using JasperFx.Core;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Persistence.EventSourcing;
using Wolverine.Runtime.Handlers;

namespace HotelManagement.Folios;

public record SettleFolio(BookingId BookingId);

public record FolioSettled([property: DcbTag] BookingId BookingId, int NightsCharged, decimal TotalCharges,
    decimal CapturedAmount, decimal ChargedAmount, decimal ReleasedAmount, DateTimeOffset SettledAt);

public record FolioSettlementFailed([property: DcbTag] BookingId BookingId, decimal CapturedAmount, string Reason,
    DateTimeOffset FailedAt);

public static class SettleFolioHandler
{
    // Jeremy, rounds 3 and 7: a lost race decides again; a gateway error (as opposed to a decline) is retried, which is
    // safe because the booking's id is the gateway's idempotency key; whatever still fails goes to the error queue
    public static void Configure(HandlerChain chain)
    {
        chain.OnException<DcbConcurrencyException>().RetryWithCooldown(50.Milliseconds(), 100.Milliseconds(), 250.Milliseconds())
            .Then.MoveToErrorQueue();
        chain.OnException<HttpRequestException>().RetryWithCooldown(1.Seconds(), 5.Seconds(), 30.Seconds())
            .Then.MoveToErrorQueue();
    }

    // The charges come from the events, not from the folio
    public static EventTagQuery Load(SettleFolio command)
        => EventTagQuery.For(command.BookingId).AndEventsOfType<RoomBooked, CheckedOut, FolioSettled, FolioSettlementFailed>();

    public static async Task<(EventsToAppend, OutgoingMessages)> Handle(SettleFolio command,
        [DcbModel] SettlementDecision? decision, IPaymentGateway gateway, HotelClock clock, ILogger<SettleFolio> logger,
        CancellationToken cancellation)
    {
        // Only the Folio Settler issues this: "not checked out" records nothing rather than failing
        if (decision is not { Booking: { } booking, CheckedOutAt: { } checkedOutAt })
        {
            logger.LogDebug("Booking {BookingId} has not been checked out: nothing to settle", command.BookingId);
            return ([], []);
        }

        // Settled or failed, it is left alone: a failed settlement is for staff, never retried automatically
        if (decision.Finished) return ([], []);

        // The nights stayed: check-in to the day of checkout, at least 1 and at most the nights booked
        var booked = booking.CheckOut.DayNumber - booking.CheckIn.DayNumber;
        var nights = Math.Clamp(clock.DayOf(checkedOutAt).DayNumber - booking.CheckIn.DayNumber, 1, booked);
        var total = nights * booking.NightlyRate;
        var capture = Math.Min(booking.HoldAmount, total);
        var remainder = total - capture;
        var key = command.BookingId.Value;

        var captured = await gateway.CaptureHold(booking.AuthorizationId, capture, key, cancellation);
        if (!captured.Approved)
            return ([new FolioSettlementFailed(command.BookingId, 0m, captured.DeclineReason ?? "Declined", clock.Now)], []);

        if (remainder > 0)
        {
            var charged = await gateway.ChargeCard(booking.CardToken, remainder, key, cancellation);
            if (!charged.Approved)
                return ([new FolioSettlementFailed(command.BookingId, capture, charged.DeclineReason ?? "Declined", clock.Now)], []);
        }

        var settled = new FolioSettled(command.BookingId, nights, total, capture, remainder, booking.HoldAmount - capture, clock.Now);
        return ([settled], [new FolioSettledV1(command.BookingId.Value, nights, total, settled.SettledAt)]);
    }
}
