using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace HotelManagement.Rooms;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'GET /api/rooms'.
// It is yours now: the scaffold never writes to this class again.
public static class GETApiRoomsEndpoint
{
    [WolverineGet("/api/room-inventory/{id}")]
    public static RoomInventory Get([Entity] RoomInventory roomInventory)
    {
        // A query changes no state. Shape the response here if it is not what was read
        return roomInventory;
    }
}
