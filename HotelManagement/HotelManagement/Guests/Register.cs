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
}
