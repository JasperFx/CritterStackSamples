using System;
using Wolverine;
using Wolverine.Persistence;
using JasperFx.Events.Tags;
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

/// <summary>The state Settle Folio decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class SettlementDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(FolioSettled e)
    {
        // TODO: fold FolioSettled into the aggregate
    }

    public void Apply(FolioSettlementFailed e)
    {
        // TODO: fold FolioSettlementFailed into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'Folio Mailer'.
// It is yours now: the scaffold never writes to this class again.
public static class FolioMailerHandler
{
    public static OutgoingMessages Handle(FolioSettled folioSettled, [Entity] Folio folio)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new OutgoingMessages { new RecordFolioSent(...) };
        throw new NotImplementedException("TODO: Folio Mailer");
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'SettleFolio'.
// It is yours now: the scaffold never writes to this class again.
public static class SettleFolioHandler
{
    public static EventTagQuery Load(SettleFolio command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags SettleFolio reads");
    }

    public static EventsToAppend Handle(SettleFolio command, [DcbModel] SettlementDecision settlementDecision)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var thisBookingHasNotBeenCheckedOut = false;   // TODO: when is "This booking has not been checked out" true?
        if (thisBookingHasNotBeenCheckedOut) throw new InvalidOperationException("This booking has not been checked out");

        // Fill this in and delete the throw -- the shape is:
        //     return new EventsToAppend { new FolioSettled(...), new FolioSettlementFailed(...) };
        throw new NotImplementedException("TODO: SettleFolio");
    }
}
