using HotelManagement.Bookings;
using HotelManagement.Stays;
using JasperFx.Events.Aggregation;

namespace HotelManagement.Folios;

[BoundaryAggregate]
public partial class SettlementDecision
{
    public RoomBooked? Booking { get; private set; }
    public DateTimeOffset? CheckedOutAt { get; private set; }
    public bool Finished { get; private set; }

    public void Apply(RoomBooked e) => Booking = e;
    public void Apply(CheckedOut e) => CheckedOutAt = e.CheckedOutAt;
    public void Apply(FolioSettled _) => Finished = true;
    public void Apply(FolioSettlementFailed _) => Finished = true;
}
