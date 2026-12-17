using HotelManagement.Infrastructure;
using HotelManagement.Stays;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Attributes;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Rooms;

public record ReadyRoom(RoomNumber RoomNumber, string CleanedBy);

public record RoomReadied([property: DcbTag] RoomNumber RoomNumber, string CleanedBy, DateTimeOffset ReadiedAt);

public static class ReadyRoomEndpoint
{
    public static EventTagQuery Load(ReadyRoom command)
        => EventTagQuery.For(command.RoomNumber).AndEventsOfType<RoomAdded, CheckedOut, RoomReadied>();

    public static ProblemDetails Validate(ReadyRoomDecision? decision)
    {
        if (decision is not { Added: true })
            return Refusal.BadRequest("room-not-found", "No room with that number exists");

        // Never checked out, or not checked out since it was last readied
        if (!decision.NeedsCleaning)
            return Refusal.BadRequest("room-already-clean", "This room has nothing to clean");

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/rooms/ready")]
    [EmptyResponse]
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static RoomReadied Post(ReadyRoom command, [DcbModel] ReadyRoomDecision decision, TimeProvider time)
        => new(command.RoomNumber, command.CleanedBy, time.GetUtcNow());
}
