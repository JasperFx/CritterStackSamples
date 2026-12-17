using HotelManagement.Bookings;
using HotelManagement.Infrastructure;
using HotelManagement.Stays;
using Marten.Events.Projections;

namespace HotelManagement.Availability;

// One document per room, keyed by its RoomNumber tag (jasperfx#1420). No event carries a night: rolls, bookings and
// checkouts carry ranges of nights, and this keeps them as ranges
public class RoomAvailabilityProjection(HotelSettings hotel) : SingleTagProjection<RoomAvailability, RoomNumber>
{
    public RoomAvailabilityProjection() : this(new HotelSettings()) { }

    // A roll seeds [fromNight, throughNight] and drops the nights before fromNight, the new start of the calendar
    public void Apply(AvailabilityRolled e, RoomAvailability room)
    {
        room.Id = e.RoomNumber;
        room.RoomType = e.RoomType;
        room.Capacity = e.Capacity;
        room.NightlyRate = e.NightlyRate;
        room.FirstNight = e.FromNight;
        room.LastNight = room.LastNight is { } last && last > e.ThroughNight ? last : e.ThroughNight;
        room.Occupied = room.Occupied.Where(x => x.Until > e.FromNight).ToList();
    }

    // A booking of the 10th to the 12th occupies the nights of the 10th and 11th
    public void Apply(RoomBooked e, RoomAvailability room)
    {
        room.Id = e.RoomNumber;
        room.Occupied.Add(new NightRange(e.CheckIn, e.CheckOut));
    }

    // An early checkout gives back the nights from the day the guest left up to the booking's checkout date. The
    // nights already stayed stay occupied, and a checkout on or after the checkout date frees nothing
    public void Apply(CheckedOut e, RoomAvailability room)
    {
        var freedFrom = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(e.CheckedOutAt, hotel.Zone).DateTime);
        if (freedFrom >= e.CheckOut) return;

        room.Occupied = room.Occupied
            .SelectMany(x => x.From < e.CheckOut && freedFrom < x.Until
                ? new[] { new NightRange(x.From, freedFrom), new NightRange(e.CheckOut, x.Until) }
                : [x])
            .Where(x => x.From < x.Until)
            .ToList();
    }
}
