using System.Globalization;
using HotelManagement.Infrastructure;
using JasperFx.Core;
using Marten;
using Wolverine;

namespace HotelManagement.Folios;

// The Folio Mailer: a folio at "Settled" is emailed to the guest
public static class FolioMailerHandler
{
    public static MailFolio Handle(FolioSettled settled) => new(settled.BookingId);
}

public static class MailFolioHandler
{
    // Jeremy, round 4: an email the gateway doesn't accept is tried again 15 minutes later
    public static readonly TimeSpan NextPass = 15.Minutes();

    public static Task<Folio?> LoadAsync(MailFolio pass, IQuerySession session, CancellationToken cancellation)
        => session.LoadAsync<Folio>(pass.BookingId.Value, cancellation);

    // Sending comes before recording: the booking's id is the email's idempotency key, so a mailer that stops between
    // the two doesn't email the guest twice
    public static async Task<OutgoingMessages> Handle(MailFolio pass, Folio? folio, IEmailGateway gateway,
        CancellationToken cancellation)
    {
        if (folio?.Status != Folio.Settled) return [];

        var reply = await gateway.SendEmail(EmailFor(folio), cancellation);
        return reply.Accepted
            ? [new RecordFolioSent(pass.BookingId, folio.Email, reply.MessageId!)]
            : [pass.DelayedFor(NextPass)];
    }

    // Everything the email shows is on the folio row
    public static EmailMessage EmailFor(Folio folio) => new(
        folio.Email.Value,
        $"Your folio for room {folio.RoomNumber}",
        string.Create(CultureInfo.InvariantCulture,
            $"Dear {folio.GuestName},\n\nRoom {folio.RoomNumber}, {folio.CheckIn:yyyy-MM-dd} to {folio.CheckOut:yyyy-MM-dd}.\n" +
            $"Nights charged: {folio.NightsCharged}. Total: {folio.TotalCharges:0.00}.\n" +
            $"Captured from your hold: {folio.CapturedAmount:0.00}. Charged to your card: {folio.ChargedAmount:0.00}.\n"),
        folio.Id);
}
