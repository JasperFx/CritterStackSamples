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
}
