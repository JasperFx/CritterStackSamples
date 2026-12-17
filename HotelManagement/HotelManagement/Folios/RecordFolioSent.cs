using JasperFx.Events;
using JasperFx.Events.Tags;
using Wolverine.Attributes;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Folios;

// The Folio Mailer's look at one folio: email it if it is settled (now, or again on a later pass)
public record MailFolio(BookingId BookingId);

public record RecordFolioSent(BookingId BookingId, GuestEmail Email, string MessageId);

public record FolioSent([property: DcbTag] BookingId BookingId, GuestEmail Email, string MessageId, DateTimeOffset SentAt);

public static class RecordFolioSentHandler
{
    public static EventTagQuery Load(RecordFolioSent command)
        => EventTagQuery.For(command.BookingId).AndEventsOfType<FolioSettled, FolioSent>();

    // Only the mailer issues this: an unsettled folio records nothing, and so does one already recorded as sent
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static FolioSent? Handle(RecordFolioSent command, [DcbModel] FolioSentDecision? decision, TimeProvider time,
        ILogger<RecordFolioSent> logger)
    {
        if (decision is not { Settled: true })
        {
            logger.LogDebug("Folio {BookingId} has not been settled: nothing to record", command.BookingId);
            return null;
        }

        return decision.Sent ? null : new FolioSent(command.BookingId, command.Email, command.MessageId, time.GetUtcNow());
    }
}
