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
}
