using HotelManagement.Bookings;
using JasperFx.Events.Aggregation;

namespace HotelManagement.Stays;

[BoundaryAggregate]
public partial class CheckOutDecision
{
    public RoomBooked? Booking { get; private set; }
    public bool CheckedIn { get; private set; }
    public bool CheckedOut { get; private set; }

    public void Apply(RoomBooked e) => Booking = e;
    public void Apply(CheckedIn _) => CheckedIn = true;
    public void Apply(CheckedOut _) => CheckedOut = true;
}
