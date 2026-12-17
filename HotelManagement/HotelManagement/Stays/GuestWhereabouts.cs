using JasperFx.Events.Aggregation;

namespace HotelManagement.Stays;

// Checked in while a Checked In has no Checked Out after it. Checking in starts the guest at the hotel (they
// checked in at the front desk); after that their latest departure or arrival says where they are
[BoundaryAggregate]
public partial class GuestWhereabouts
{
    public HashSet<Guid> Stays { get; } = new();
    public bool AtTheHotel { get; private set; }
    public bool IsCheckedIn => Stays.Count > 0;

    public void Apply(CheckedIn e)
    {
        Stays.Add(e.BookingId.Value);
        AtTheHotel = true;
    }

    public void Apply(CheckedOut e) => Stays.Remove(e.BookingId.Value);
    public void Apply(GuestLeftHotel _) => AtTheHotel = false;
    public void Apply(GuestArrivedAtHotel _) => AtTheHotel = true;
}
