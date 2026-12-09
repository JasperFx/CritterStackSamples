using JasperFx.Events.Tags;
using System;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Stays;

/// <summary>The Check-out Automation looks at one Guest Roster row.</summary>
public record ReviewGuestRosterRow(Guid BookingId);

/// <summary>Check out a guest who has left after their stay ended.</summary>
public record CheckOutDepartedGuest(Guid BookingId, string Email);

/// <summary>The state Check Out Departed Guest decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class DepartedGuestDecision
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

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'CheckOutDepartedGuest'.
// It is yours now: the scaffold never writes to this class again.
public static class CheckOutDepartedGuestHandler
{
    public static EventTagQuery Load(CheckOutDepartedGuest command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags CheckOutDepartedGuest reads");
    }

    public static CheckedOut Handle(
        CheckOutDepartedGuest command,
        [DcbModel] DepartedGuestDecision departedGuestDecision)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var thisBookingHasNotBeenCheckedIn = false;   // TODO: when is "This booking has not been checked in" true?
        if (thisBookingHasNotBeenCheckedIn) throw new InvalidOperationException("This booking has not been checked in");

        // Fill this in and delete the throw -- the shape is:
        //     return new CheckedOut(...);   // appended through the DepartedGuestDecision boundary
        throw new NotImplementedException("TODO: CheckOutDepartedGuest");
    }
}
