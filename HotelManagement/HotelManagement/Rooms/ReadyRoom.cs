using HotelManagement.Infrastructure;
using HotelManagement.Stays;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Rooms;

/// <summary>A Manager marks a room clean from the Maintenance UI.</summary>
public record ReadyRoom(int RoomNumber, string CleanedBy);

/// <summary>A room was cleaned after a checkout. Tagged with the room.</summary>
public record RoomReadied(int RoomNumber, string CleanedBy, DateTimeOffset ReadiedAt);

/// <summary>The state Ready Room decides on: does the room exist, and has it been checked out since it was last readied?</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class ReadyRoomDecision
{
    public bool Exists { get; private set; }
    public bool NeedsCleaning { get; private set; }

    public void Apply(RoomAdded e) => Exists = true;
    public void Apply(CheckedOut e) => NeedsCleaning = true;
    public void Apply(RoomReadied e) => NeedsCleaning = false;
}

public static class ReadyRoomEndpoint
{
    public static EventTagQuery Load(ReadyRoom command)
        => EventTagQuery.For(new RoomNumber(command.RoomNumber)).AndEventsOfType<RoomAdded, CheckedOut, RoomReadied>();

    // The guard names the state the command requires: a room that exists and has something to clean
    public static ProblemDetails Validate(ReadyRoomDecision? decision) => decision switch
    {
        null or { Exists: false } => Refusals.RoomNotFound.ToProblem(),
        { NeedsCleaning: false } => Refusals.RoomAlreadyClean.ToProblem(),
        _ => WolverineContinue.NoProblems
    };

    [WolverinePost("/api/rooms/ready")]
    [EmptyResponse]
    public static RoomReadied Post(ReadyRoom command, [DcbModel] ReadyRoomDecision decision, TimeProvider time)
        => new(command.RoomNumber, command.CleanedBy, time.GetUtcNow());
}
