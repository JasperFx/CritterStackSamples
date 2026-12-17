using JasperFx.Events.Aggregation;

namespace HotelManagement.Folios;

[BoundaryAggregate]
public partial class FolioSentDecision
{
    public bool Settled { get; private set; }
    public bool Sent { get; private set; }

    public void Apply(FolioSettled _) => Settled = true;
    public void Apply(FolioSent _) => Sent = true;
}
