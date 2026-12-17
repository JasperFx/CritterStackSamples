using JasperFx.Events.Aggregation;

namespace HotelManagement.Availability;

// Has this week been extended already?
[BoundaryAggregate]
public partial class BookingWindowDecision
{
    public bool Extended { get; private set; }

    public void Apply(BookingWindowExtended _) => Extended = true;
}
