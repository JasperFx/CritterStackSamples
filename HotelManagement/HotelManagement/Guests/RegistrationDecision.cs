using JasperFx.Events.Aggregation;

namespace HotelManagement.Guests;

// At most one guest per email
[BoundaryAggregate]
public partial class RegistrationDecision
{
    public bool Registered { get; private set; }

    public void Apply(Registered _) => Registered = true;
}
