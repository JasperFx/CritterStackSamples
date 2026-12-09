using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Rooms;

/// <summary>A Manager marks a room clean from the Maintenance UI.</summary>
public record ReadyRoom(int RoomNumber, string CleanedBy);

/// <summary>A room was cleaned after a checkout. Tagged with the room.</summary>
public record RoomReadied(int RoomNumber, string CleanedBy, DateTimeOffset ReadiedAt);

/// <summary>The state Ready Room decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class ReadyRoomDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(RoomReadied e)
    {
        // TODO: fold RoomReadied into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ReadyRoom'.
// It is yours now: the scaffold never writes to this class again.
public static class ReadyRoomEndpoint
{
    public static ProblemDetails Validate(ReadyRoom command)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var noRoomWithThatNumberExists = false;   // TODO: when is "No room with that number exists" true?
        if (noRoomWithThatNumberExists) return new ProblemDetails { Detail = "No room with that number exists", Status = 400 };
        var thisRoomHasNothingToClean = false;   // TODO: when is "This room has nothing to clean" true?
        if (thisRoomHasNothingToClean) return new ProblemDetails { Detail = "This room has nothing to clean", Status = 400 };
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/ready-room")]
    [EmptyResponse]
    public static EventTagQuery Load(ReadyRoom command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags ReadyRoom reads");
    }

    public static RoomReadied Post(ReadyRoom command, [DcbModel] ReadyRoomDecision readyRoomDecision)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new RoomReadied(...);   // appended through the ReadyRoomDecision boundary
        throw new NotImplementedException("TODO: ReadyRoom");
    }
}
