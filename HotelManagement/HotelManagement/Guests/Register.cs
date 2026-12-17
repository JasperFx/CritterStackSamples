using HotelManagement.Contracts;
using HotelManagement.Infrastructure;
using JasperFx.Events;
using JasperFx.Events.Tags;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace HotelManagement.Guests;

// The password is a credential, not domain state: it never reaches an event
public record Register(string Name, GuestEmail Email, string Password);

public record Registered([property: DcbTag] GuestEmail Email, string Name, DateTimeOffset RegisteredAt);

public static class RegisterEndpoint
{
    // The boundary: every Registered for this email. A second registration racing this one lands inside it
    public static EventTagQuery Load(Register command)
        => EventTagQuery.For(command.Email).AndEventsOfType<Registered>();

    public static ProblemDetails Validate(RegistrationDecision? decision)
        => decision is { Registered: true }
            ? Refusal.Conflict("guest-already-registered", "A guest cannot be registered more than once")
            : WolverineContinue.NoProblems;

    // Jeremy, round 7: a lost race is decided again, against fresh state, then answers 409
    [WolverinePost("/api/guests")]
    [RetryNow(typeof(DcbConcurrencyException), 50, 100, 250)]
    public static (EventsToAppend, OutgoingMessages) Post(Register command, [DcbModel] RegistrationDecision? decision,
        TimeProvider time)
    {
        var registered = new Registered(command.Email, command.Name, time.GetUtcNow());
        return ([registered], [new GuestRegisteredV1(command.Email.Value, command.Name, registered.RegisteredAt)]);
    }
}
