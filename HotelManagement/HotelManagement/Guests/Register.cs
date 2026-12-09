using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Guests;

/// <summary>A prospective guest signs up on the Registration UI.</summary>
public record Register(string Name, string Email, string Password);

/// <summary>
/// A guest was registered. The password is a credential, not domain state, so it is not here. Tagged with the
/// guest's email.
/// </summary>
public record Registered(string Email, string Name, DateTimeOffset RegisteredAt);

/// <summary>The state Register decides on, folded from its consistency boundary.</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class RegistrationDecision
{
    // TODO: fold the boundary's events
    public void Evolve(JasperFx.Events.IEvent e)
    {
    }

    public void Apply(Registered e)
    {
        // TODO: fold Registered into the aggregate
    }
}

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'Register'.
// It is yours now: the scaffold never writes to this class again.
public static class RegisterEndpoint
{
    public static ProblemDetails Validate(Register command)
    {
        // One guard per refusal the Event Model declares with Refuses("..."). Replace each `false`
        // with the rule; the message is the one the specifications bind to.
        var aGuestCannotBeRegisteredMoreThanOnce = false;   // TODO: when is "A guest cannot be registered more than once" true?
        if (aGuestCannotBeRegisteredMoreThanOnce) return new ProblemDetails { Detail = "A guest cannot be registered more than once", Status = 400 };
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/register")]
    [EmptyResponse]
    public static EventTagQuery Load(Register command)
    {
        // The tags this decision reads -- a DCB tag is a strong-typed identifier:
        //     return EventTagQuery.For(command.SomeId).Or(command.OtherId);
        throw new NotImplementedException("TODO: the tags Register reads");
    }

    public static Registered Post(Register command, [DcbModel] RegistrationDecision registrationDecision)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new Registered(...);   // appended through the RegistrationDecision boundary
        throw new NotImplementedException("TODO: Register");
    }
}
