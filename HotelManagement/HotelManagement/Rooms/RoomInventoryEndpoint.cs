using Marten;
using Marten.AspNetCore;
using Wolverine.Http;

namespace HotelManagement.Rooms;

public static class RoomInventoryEndpoint
{
    // Every room, in room number order
    [WolverineGet("/api/rooms")]
    public static StreamMany<RoomInventory> Get(IQuerySession session)
        => new(session.Query<RoomInventory>().OrderBy(x => x.Id));
}
