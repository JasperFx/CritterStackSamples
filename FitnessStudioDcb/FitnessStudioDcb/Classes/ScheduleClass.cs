using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Marten;

namespace FitnessStudioDcb.Classes;

public record ScheduleClass(string Title, int Capacity);

public static class ScheduleClassEndpoint
{
    public static ProblemDetails Validate(ScheduleClass command)
        => command.Capacity > 0
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "A class needs at least one spot", Status = 400 };

    // Each class is a stream of its own. A tag query doesn't care which stream an event is on: the ClassScheduled
    // is found by its ClassId tag, which its [DcbTag] member adds when Marten builds the event
    [WolverinePost("/api/classes")]
    public static (CreationResponse<Guid>, StartStreamWithoutAggregate) Post(ScheduleClass command)
    {
        var id = Guid.CreateVersion7();

        return (
            new CreationResponse<Guid>($"/api/classes/{id}/roster", id),
            MartenOps.StartStream(id, new ClassScheduled(new ClassId(id), command.Title, command.Capacity)));
    }
}
