using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace HotelManagement.Rooms;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'GET /api/cleaning-schedule'.
// It is yours now: the scaffold never writes to this class again.
public static class GETApiCleaningScheduleEndpoint
{
    [WolverineGet("/api/cleaning-schedule/{id}")]
    public static CleaningSchedule Get([Entity] CleaningSchedule cleaningSchedule)
    {
        // A query changes no state. Shape the response here if it is not what was read
        return cleaningSchedule;
    }
}
