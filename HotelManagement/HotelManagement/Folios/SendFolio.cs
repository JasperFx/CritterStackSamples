using JasperFx.Events.EventModeling;
using HotelManagement.Infrastructure;
using JasperFx.Events.Tags;
using Wolverine.Attributes;
using Wolverine.Persistence;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Folios;

/// <summary>The Folio Mailer looks at one folio.</summary>
public record ReviewFolioForMailing(Guid BookingId);

/// <summary>Record that the email gateway accepted a folio's email.</summary>
public record RecordFolioSent(Guid BookingId, string Email, string MessageId);

/// <summary>The guest was emailed their folio. Tagged with the booking.</summary>
public record FolioSent(Guid BookingId, string Email, string MessageId, DateTimeOffset SentAt);

#region sample_hotel_folio_mailer

/// <summary>
/// The Folio Mailer: emails each folio at Settled, then records that it was sent. Sending comes before recording, so a
/// mailer that stops between the two sends again on its next pass; the booking id as the idempotency key keeps the
/// guest from getting it twice.
/// </summary>
[WolverineHandler]
public static class FolioMailer
{
    public static ReviewFolioForMailing Handle(FolioSettled e) => new(e.BookingId);

    public static async Task<RecordFolioSent?> Handle(ReviewFolioForMailing review,
        [Entity(nameof(ReviewFolioForMailing.BookingId), Required = false)] Folio? folio,
        IEmailGateway gateway, CancellationToken cancellation)
    {
        // A folio whose settlement failed is not sent: staff resolve it first
        if (folio?.Status != Folio.Settled) return null;

        var reply = await gateway.SendAsync(EmailFor(folio), cancellation);

        // Not accepted: the folio stays at Settled and goes out on a later pass
        return reply.Accepted ? new RecordFolioSent(folio.BookingId, folio.Email, reply.MessageId!) : null;
    }

    public static OutgoingEmail EmailFor(Folio folio) => new(
        folio.Email,
        $"Your folio for room {folio.RoomNumber}",
        $"""
         Dear {folio.GuestName},

         Thank you for staying with us in room {folio.RoomNumber}, {folio.CheckIn:d MMMM} to {folio.CheckOut:d MMMM yyyy}.

         Nights charged:  {folio.NightsCharged} at {folio.NightlyRate:0.00}
         Total charges:   {folio.TotalCharges:0.00}
         Taken from the hold on your card: {folio.CapturedAmount:0.00}
         Charged to your card:             {folio.ChargedAmount:0.00}
         """,
        folio.BookingId);
}

#endregion

/// <summary>The state Record Folio Sent decides on: settled, and sent already?</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class FolioSentDecision
{
    public bool Settled { get; private set; }
    public bool Sent { get; private set; }

    public void Apply(FolioSettled e) => Settled = true;
    public void Apply(FolioSent e) => Sent = true;
}

// A command the automation issues, so the Event Model's slice is a Command, not the Automation Wolverine would guess
[SlicePattern(SlicePattern.Command)]
public static class RecordFolioSentHandler
{
    public static EventTagQuery Load(RecordFolioSent command)
        => EventTagQuery.For(new BookingId(command.BookingId)).AndEventsOfType<FolioSettled, FolioSent>();

    public static IEnumerable<object> Handle(RecordFolioSent command, [DcbModel] FolioSentDecision? decision, TimeProvider time)
    {
        if (decision is not { Settled: true }) throw Refusals.FolioNotSettled.ToException();

        // Recorded already: left alone
        if (decision.Sent) yield break;

        yield return new FolioSent(command.BookingId, command.Email, command.MessageId, time.GetUtcNow());
    }
}
