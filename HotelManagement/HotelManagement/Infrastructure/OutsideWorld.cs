using HotelManagement.Availability;
using HotelManagement.Stays;
using Wolverine.Http;

namespace HotelManagement.Infrastructure;

/// <summary>
/// Stand-ins for the two feeds the Event Model takes from outside the domain: the weekly clock and the guests'
/// phones. A real deployment would hear them from a scheduler and a mobile backend, through a broker. Each endpoint
/// hands the message straight to Wolverine, which sends it to the handler that translates it.
/// </summary>
public static class OutsideWorldEndpoints
{
    // Each is the inbound edge of a translation slice, so describe-event-model reports a Pattern disagreement on the
    // two: Wolverine.HTTP derives a Command for the endpoint, and the handler is the Translation. [SlicePattern] on an
    // endpoint method does not settle it (see SKILLS-NOTES.md)
    [WolverinePost("/api/outside/week-elapsed")]
    [EmptyResponse]
    public static WeekElapsed TickTheWeeklyClock(WeekElapsed tick) => tick;

    [WolverinePost("/api/outside/positions")]
    [EmptyResponse]
    public static PositionUpdated ReportAPosition(PositionUpdated position) => position;
}
