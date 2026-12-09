using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace HotelManagement.Availability;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'GET /api/availability'.
// It is yours now: the scaffold never writes to this class again.
public static class GETApiAvailabilityEndpoint
{
    [WolverineGet("/api/room-availability/{id}")]
    public static RoomAvailability Get([Entity] RoomAvailability roomAvailability)
    {
        // A query changes no state. Shape the response here if it is not what was read
        return roomAvailability;
    }
}
