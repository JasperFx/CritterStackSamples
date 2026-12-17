using Marten;
using Marten.AspNetCore;
using Wolverine.Http;

namespace HotelManagement.Rooms;

public static class CleaningScheduleEndpoint
{
    // The housekeeping list, by the guest's checkout date, then room
    [WolverineGet("/api/cleaning-schedule")]
    public static StreamMany<CleaningSchedule> Get(IQuerySession session)
        => new(session.Query<CleaningSchedule>().OrderBy(x => x.GuestCheckOut).ThenBy(x => x.RoomNumber));
}
