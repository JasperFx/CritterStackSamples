using Marten.Events.Projections;

namespace HotelManagement.Rooms;

// One row per room, keyed by its RoomNumber tag (jasperfx#1420). Bookings don't touch it: it is the inventory
public class RoomInventoryProjection : SingleTagProjection<RoomInventory, RoomNumber>
{
    public RoomInventory Create(RoomAdded e) => new()
    {
        Id = e.RoomNumber, Floor = e.Floor, RoomType = e.RoomType, Capacity = e.Capacity, NightlyRate = e.NightlyRate
    };
}
