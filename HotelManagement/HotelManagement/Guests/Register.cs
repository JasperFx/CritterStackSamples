using HotelManagement.Infrastructure;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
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

/// <summary>The state Register decides on: has this email been registered before?</summary>
[JasperFx.Events.Aggregation.BoundaryAggregate]
public partial class RegistrationDecision
{
    public bool AlreadyRegistered { get; private set; }

    public void Apply(Registered e) => AlreadyRegistered = true;
}

#region sample_hotel_register_endpoint

public static class RegisterEndpoint
{
    // The consistency boundary: every Registered for this email. A second registration racing this one lands inside
    // it, so one of the two fails its save
    public static EventTagQuery Load(Register command)
        => EventTagQuery.For(new GuestEmail(command.Email)).AndEventsOfType<Registered>();

    // When no event matched at all the decision is null: the email is free
    public static ProblemDetails Validate(RegistrationDecision? decision)
        => decision is { AlreadyRegistered: true }
            ? Refusals.GuestAlreadyRegistered.ToProblem()
            : WolverineContinue.NoProblems;

    [WolverinePost("/api/guests")]
    [EmptyResponse]
    public static Registered Post(Register command, [DcbModel] RegistrationDecision? decision, TimeProvider time)
        => new(command.Email, command.Name, time.GetUtcNow());
}

#endregion
