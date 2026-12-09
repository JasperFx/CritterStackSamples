using HotelManagement.Rooms;
using JasperFx;
using Marten.Events.Projections;

namespace HotelManagement.Availability;

/// <summary>How far one room's availability has been seeded. Null until its first roll.</summary>
public class AvailabilityHorizon
{
    [Identity] public int RoomNumber { get; set; }
    public string RoomType { get; set; } = "";
    public int Capacity { get; set; }
    public decimal NightlyRate { get; set; }
    public DateOnly? SeededThrough { get; set; }
}

public class AvailabilityHorizonProjection : MultiStreamProjection<AvailabilityHorizon, int>
{
    public AvailabilityHorizonProjection()
    {
        Identity<RoomAdded>(e => e.RoomNumber);
        Identity<AvailabilityRolled>(e => e.RoomNumber);
    }

    public static AvailabilityHorizon Create(RoomAdded e) => new()
    {
        RoomNumber = e.RoomNumber,
        RoomType = e.RoomType,
        Capacity = e.Capacity,
        NightlyRate = e.NightlyRate
    };

    public void Apply(AvailabilityRolled e, AvailabilityHorizon horizon)
    {
        if (horizon.SeededThrough is null || e.ThroughNight > horizon.SeededThrough) horizon.SeededThrough = e.ThroughNight;
    }
}
