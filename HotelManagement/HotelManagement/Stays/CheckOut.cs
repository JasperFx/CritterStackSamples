using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;
using HotelManagement.Folios;
using Wolverine.Persistence;

namespace HotelManagement.Stays;

/// <summary>A guest checks out on the Check-out Screen.</summary>
public record CheckOut(Guid BookingId, string Email);

/// <summary>
/// A booking was checked out, by the guest or by the Check-out Automation. Carries the booking's CheckOut date so an
/// early checkout gives back the nights left. Tagged with the booking, the room and the guest's email.
/// </summary>
public record CheckedOut(Guid BookingId, int RoomNumber, string Email, DateOnly CheckOut, DateTimeOffset CheckedOutAt);

/// <summary>The state Check Out decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class CheckOutDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(CheckedOut e)
    {
        // TODO: fold CheckedOut into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'CheckOut'.
// It is yours now: the scaffold never writes to this class again.
public static class CheckOutEndpoint
{
    public static ProblemDetails Validate(CheckOut command)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var noBookingMatchesThatIdAndEmail = false;   // TODO: when is "No booking matches that id and email" true?
        if (noBookingMatchesThatIdAndEmail) return new ProblemDetails { Detail = "No booking matches that id and email", Status = 400 };
        var thisBookingHasNotBeenCheckedIn = false;   // TODO: when is "This booking has not been checked in" true?
        if (thisBookingHasNotBeenCheckedIn) return new ProblemDetails { Detail = "This booking has not been checked in", Status = 400 };
        var thisBookingHasAlreadyBeenCheckedOut = false;   // TODO: when is "This booking has already been checked out" true?
        if (thisBookingHasAlreadyBeenCheckedOut) return new ProblemDetails { Detail = "This booking has already been checked out", Status = 400 };
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/check-out")]
    [EmptyResponse]
    public static EventTagQuery Load(CheckOut command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags CheckOut reads");
    }

    public static CheckedOut Post(CheckOut command, [DcbModel] CheckOutDecision checkOutDecision)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new CheckedOut(...);   // appended through the CheckOutDecision boundary
        throw new NotImplementedException("TODO: CheckOut");
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'Folio Settler'.
// It is yours now: the scaffold never writes to this class again.
public static class FolioSettlerHandler
{
    public static OutgoingMessages Handle(CheckedOut checkedOut, [Entity] Folio folio)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new OutgoingMessages { new SettleFolio(...) };
        throw new NotImplementedException("TODO: Folio Settler");
    }
}
