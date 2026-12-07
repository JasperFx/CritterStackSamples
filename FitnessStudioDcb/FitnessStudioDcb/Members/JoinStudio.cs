using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Marten;

namespace FitnessStudioDcb.Members;

public record JoinStudio(string Name, int MaxActiveBookings);

public static class JoinStudioEndpoint
{
    public static ProblemDetails Validate(JoinStudio command)
        => command.MaxActiveBookings > 0
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "A membership allows at least one booking", Status = 400 };

    // The member's own stream. The MemberJoined is tagged with its MemberId by the tag rule in Program.cs
    [WolverinePost("/api/members")]
    public static (CreationResponse<Guid>, StartStreamWithoutAggregate) Post(JoinStudio command)
    {
        var id = Guid.CreateVersion7();

        return (
            new CreationResponse<Guid>($"/api/members/{id}", id),
            MartenOps.StartStream(id, new MemberJoined(id, command.Name, command.MaxActiveBookings)));
    }
}
