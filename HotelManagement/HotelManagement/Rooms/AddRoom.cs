using HotelManagement.Infrastructure;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Attributes;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Rooms;

public record AddRoom(RoomNumber RoomNumber, int Floor, string RoomType, int Capacity, decimal NightlyRate);

public record RoomAdded([property: DcbTag] RoomNumber RoomNumber, int Floor, string RoomType, int Capacity, decimal NightlyRate);

public static class AddRoomEndpoint
{
    // The Booking Screen sends Any to mean every type, so no room may be of that type
    public const string AnyRoomType = "Any";

    public static EventTagQuery Load(AddRoom command)
        => EventTagQuery.For(command.RoomNumber).AndEventsOfType<RoomAdded>();

    public static ProblemDetails Validate(AddRoom command, AddRoomDecision? decision)
    {
        if (string.Equals(command.RoomType?.Trim(), AnyRoomType, StringComparison.OrdinalIgnoreCase))
            return Refusal.BadRequest("room-type-reserved", "Any is reserved and cannot be a room type");

        if (decision is { Added: true })
            return Refusal.Conflict("room-already-exists", "A room with that number already exists");

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/rooms")]
    [EmptyResponse]
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static RoomAdded Post(AddRoom command, [DcbModel] AddRoomDecision? decision)
        => new(command.RoomNumber, command.Floor, command.RoomType, command.Capacity, command.NightlyRate);
}
