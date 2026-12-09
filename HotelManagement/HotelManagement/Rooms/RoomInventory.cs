using JasperFx;
using JasperFx.Events.Aggregation;
using Marten;
using Marten.Events.Projections;
using Wolverine.Http;

namespace HotelManagement.Rooms;

/// <summary>One room in the hotel's inventory, as Room Added recorded it.</summary>
public class RoomInventory
{
    [Identity] public int RoomNumber { get; set; }
    public int Floor { get; set; }
    public string RoomType { get; set; } = "";
    public int Capacity { get; set; }
    public decimal NightlyRate { get; set; }
}

/// <summary>One row per room, keyed by its number. Rooms are not streams in a DCB model, so it groups by the event.</summary>
public class RoomInventoryProjection : MultiStreamProjection<RoomInventory, int>
{
    public RoomInventoryProjection() => Identity<RoomAdded>(e => e.RoomNumber);

    public static RoomInventory Create(RoomAdded e) => new()
    {
        RoomNumber = e.RoomNumber,
        Floor = e.Floor,
        RoomType = e.RoomType,
        Capacity = e.Capacity,
        NightlyRate = e.NightlyRate
    };
}

/// <summary>What the Room Management screen lists.</summary>
public record RoomInventoryList(IReadOnlyList<RoomInventory> Rooms);

public static class RoomInventoryEndpoint
{
    /// <summary>The Room Management screen: every room, in room number order.</summary>
    [WolverineGet("/api/rooms")]
    public static async Task<RoomInventoryList> Get(IQuerySession session, CancellationToken cancellation)
        => new(await session.Query<RoomInventory>().OrderBy(x => x.RoomNumber).ToListAsync(cancellation));
}
