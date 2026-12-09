using JasperFx.Events.Tags;
using System;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Folios;

/// <summary>The Folio Mailer looks at one folio.</summary>
public record ReviewFolioForMailing(Guid BookingId);

/// <summary>Record that the email gateway accepted a folio's email.</summary>
public record RecordFolioSent(Guid BookingId, string Email, string MessageId);

/// <summary>The guest was emailed their folio. Tagged with the booking.</summary>
public record FolioSent(Guid BookingId, string Email, string MessageId, DateTimeOffset SentAt);

/// <summary>The state Record Folio Sent decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class FolioSentDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(FolioSent e)
    {
        // TODO: fold FolioSent into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RecordFolioSent'.
// It is yours now: the scaffold never writes to this class again.
public static class RecordFolioSentHandler
{
    public static EventTagQuery Load(RecordFolioSent command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags RecordFolioSent reads");
    }

    public static FolioSent Handle(RecordFolioSent command, [DcbModel] FolioSentDecision folioSentDecision)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var thisFolioHasNotBeenSettled = false;   // TODO: when is "This folio has not been settled" true?
        if (thisFolioHasNotBeenSettled) throw new InvalidOperationException("This folio has not been settled");

        // Fill this in and delete the throw -- the shape is:
        //     return new FolioSent(...);   // appended through the FolioSentDecision boundary
        throw new NotImplementedException("TODO: RecordFolioSent");
    }
}
