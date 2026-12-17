using HotelManagement.Bookings;
using HotelManagement.Guests;
using HotelManagement.Rooms;
using JasperFx.Events.Aggregation;

namespace HotelManagement.Stays;

[BoundaryAggregate]
public partial class CheckInDecision
{
    public RoomBooked? Booking { get; private set; }
    public bool CheckedIn { get; private set; }
    public string GuestName { get; private set; } = "";

    // Checked out since it was last readied: still being cleaned. A room never checked out needs no cleaning
    public bool RoomNeedsCleaning { get; private set; }

    public void Apply(RoomBooked e) => Booking = e;
    public void Apply(CheckedIn _) => CheckedIn = true;
    public void Apply(Registered e) => GuestName = e.Name;
    public void Apply(CheckedOut _) => RoomNeedsCleaning = true;
    public void Apply(RoomReadied _) => RoomNeedsCleaning = false;
}
