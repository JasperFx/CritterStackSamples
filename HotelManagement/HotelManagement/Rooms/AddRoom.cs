using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;
using HotelManagement.Availability;
using Wolverine.Persistence;

namespace HotelManagement.Rooms;

/// <summary>The Manager adds a room to the hotel's inventory.</summary>
public record AddRoom(int RoomNumber, int Floor, string RoomType, int Capacity, decimal NightlyRate);

/// <summary>A room was added. Its number is its identity. Tagged with the room.</summary>
public record RoomAdded(int RoomNumber, int Floor, string RoomType, int Capacity, decimal NightlyRate);

/// <summary>The state Add Room decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class AddRoomDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(RoomAdded e)
    {
        // TODO: fold RoomAdded into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'AddRoom'.
// It is yours now: the scaffold never writes to this class again.
public static class AddRoomEndpoint
{
    public static ProblemDetails Validate(AddRoom command)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var aRoomWithThatNumberAlreadyExists = false;   // TODO: when is "A room with that number already exists" true?
        if (aRoomWithThatNumberAlreadyExists) return new ProblemDetails { Detail = "A room with that number already exists", Status = 400 };
        var anyIsReservedAndCannotBeARoomType = false;   // TODO: when is "Any is reserved and cannot be a room type" true?
        if (anyIsReservedAndCannotBeARoomType) return new ProblemDetails { Detail = "Any is reserved and cannot be a room type", Status = 400 };
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/add-room")]
    [EmptyResponse]
    public static EventTagQuery Load(AddRoom command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags AddRoom reads");
    }

    public static RoomAdded Post(AddRoom command, [DcbModel] AddRoomDecision addRoomDecision)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new RoomAdded(...);   // appended through the AddRoomDecision boundary
        throw new NotImplementedException("TODO: AddRoom");
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'Availability Maintainer'.
// It is yours now: the scaffold never writes to this class again.
public static class AvailabilityMaintainerHandler
{
    public static OutgoingMessages Handle(
        RoomAdded roomAdded,
        [Entity] BookingWindow bookingWindow,
        [Entity] AvailabilityHorizon availabilityHorizon)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new OutgoingMessages { new RollAvailability(...) };
        throw new NotImplementedException("TODO: Availability Maintainer");
    }

    public static OutgoingMessages Handle(
        BookingWindowExtended bookingWindowExtended,
        [Entity] BookingWindow bookingWindow,
        [Entity] AvailabilityHorizon availabilityHorizon)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new OutgoingMessages { new RollAvailability(...) };
        throw new NotImplementedException("TODO: Availability Maintainer");
    }

    public static OutgoingMessages Handle(
        AvailabilityRolled availabilityRolled,
        [Entity] BookingWindow bookingWindow,
        [Entity] AvailabilityHorizon availabilityHorizon)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new OutgoingMessages { new RollAvailability(...) };
        throw new NotImplementedException("TODO: Availability Maintainer");
    }
}
