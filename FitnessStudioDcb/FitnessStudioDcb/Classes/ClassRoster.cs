using JasperFx.Events.Aggregation;

namespace FitnessStudioDcb.Classes;

#region sample_fitness_studio_class_roster

/// <summary>
/// A class and who is booked into it, folded from the events tagged with its <see cref="ClassId" />. A pure
/// boundary aggregate: it has no stream identity of its own, so [BoundaryAggregate] is what makes the source
/// generator write its evolver. That needs the class to be partial.
/// </summary>
[BoundaryAggregate]
public partial class ClassRoster
{
    public ClassId? Class { get; private set; }
    public string Title { get; private set; } = "";
    public int Capacity { get; private set; }
    public bool Cancelled { get; private set; }
    public List<MemberId> Booked { get; } = [];

    public void Apply(ClassScheduled e)
    {
        Class = e.Class;
        Title = e.Title;
        Capacity = e.Capacity;
    }

    public void Apply(SpotBooked e) => Booked.Add(new MemberId(e.Member));

    public void Apply(ClassCancelled e) => Cancelled = true;
}

#endregion
