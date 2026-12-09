using HotelManagement.Infrastructure;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Rooms;

/// <summary>The Manager adds a room to the hotel's inventory.</summary>
public record AddRoom(int RoomNumber, int Floor, string RoomType, int Capacity, decimal NightlyRate);

/// <summary>A room was added. Its number is its identity. Tagged with the room.</summary>
public record RoomAdded(int RoomNumber, int Floor, string RoomType, int Capacity, decimal NightlyRate);

/// <summary>The state Add Room decides on: is the room number taken?</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class AddRoomDecision
{
    public bool Exists { get; private set; }

    public void Apply(RoomAdded e) => Exists = true;
}

public static class AddRoomEndpoint
{
    /// <summary>What the Booking Screen sends to mean "a room of any type", so no room may be called it.</summary>
    public const string AnyRoomType = "Any";

    public static EventTagQuery Load(AddRoom command)
        => EventTagQuery.For(new RoomNumber(command.RoomNumber)).AndEventsOfType<RoomAdded>();

    public static ProblemDetails Validate(AddRoom command, AddRoomDecision? decision)
    {
        if (string.Equals(command.RoomType, AnyRoomType, StringComparison.OrdinalIgnoreCase))
            return Refusals.RoomTypeReserved.ToProblem();

        if (decision is { Exists: true }) return Refusals.RoomAlreadyExists.ToProblem();

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/rooms")]
    [EmptyResponse]
    public static RoomAdded Post(AddRoom command, [DcbModel] AddRoomDecision? decision)
        => new(command.RoomNumber, command.Floor, command.RoomType, command.Capacity, command.NightlyRate);
}
