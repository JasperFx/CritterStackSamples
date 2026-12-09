using System;
using Wolverine;
using Wolverine.Persistence;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

/// <summary>A guest checks in with their booking id and the email they booked with.</summary>
public record CheckIn(Guid BookingId, string Email, int RoomNumber);

/// <summary>A guest checked in. Tagged with the booking and the guest's email.</summary>
public record CheckedIn(Guid BookingId, string Email, string GuestName, int RoomNumber, DateOnly CheckOut, DateTimeOffset CheckedInAt);

/// <summary>The state Check-in decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class CheckInDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(CheckedIn e)
    {
        // TODO: fold CheckedIn into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'Check-out Automation'.
// It is yours now: the scaffold never writes to this class again.
public static class CheckOutAutomationHandler
{
    public static OutgoingMessages Handle(CheckedIn checkedIn, [Entity] GuestRoster guestRoster)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new OutgoingMessages { new CheckOutDepartedGuest(...) };
        throw new NotImplementedException("TODO: Check-out Automation");
    }

    public static OutgoingMessages Handle(GuestLeftHotel guestLeftHotel, [Entity] GuestRoster guestRoster)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new OutgoingMessages { new CheckOutDepartedGuest(...) };
        throw new NotImplementedException("TODO: Check-out Automation");
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'CheckIn'.
// It is yours now: the scaffold never writes to this class again.
public static class CheckInEndpoint
{
    public static ProblemDetails Validate(CheckIn command)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var noBookingMatchesThatIdAndEmail = false;   // TODO: when is "No booking matches that id and email" true?
        if (noBookingMatchesThatIdAndEmail) return new ProblemDetails { Detail = "No booking matches that id and email", Status = 400 };
        var thisBookingHasAlreadyBeenCheckedIn = false;   // TODO: when is "This booking has already been checked in" true?
        if (thisBookingHasAlreadyBeenCheckedIn) return new ProblemDetails { Detail = "This booking has already been checked in", Status = 400 };
        var checkInOpensOnTheFirstDayOfTheStay = false;   // TODO: when is "Check-in opens on the first day of the stay" true?
        if (checkInOpensOnTheFirstDayOfTheStay) return new ProblemDetails { Detail = "Check-in opens on the first day of the stay", Status = 400 };
        var thisStayHasAlreadyEnded = false;   // TODO: when is "This stay has already ended" true?
        if (thisStayHasAlreadyEnded) return new ProblemDetails { Detail = "This stay has already ended", Status = 400 };
        var thisRoomIsStillBeingCleaned = false;   // TODO: when is "This room is still being cleaned" true?
        if (thisRoomIsStillBeingCleaned) return new ProblemDetails { Detail = "This room is still being cleaned", Status = 400 };
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/check-in")]
    [EmptyResponse]
    public static EventTagQuery Load(CheckIn command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags CheckIn reads");
    }

    public static CheckedIn Post(CheckIn command, [DcbModel] CheckInDecision checkInDecision)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new CheckedIn(...);   // appended through the CheckInDecision boundary
        throw new NotImplementedException("TODO: CheckIn");
    }
}
