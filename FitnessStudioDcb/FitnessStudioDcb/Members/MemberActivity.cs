using Marten.Events.Projections;

namespace FitnessStudioDcb.Members;

#region sample_fitness_studio_member_activity

/// <summary>
/// One document per member, with everything that happened to them in the studio. The events come from the
/// member's own stream, from every class they booked, and from every class cancelled under them
/// </summary>
public class MemberActivity
{
    // The value the MemberId tag wraps
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public int MaxActiveBookings { get; set; }
    public int SpotsBooked { get; set; }
    public int ActiveBookings { get; set; }
    public int ClassesCancelled { get; set; }
}

public partial class MemberActivityProjection : MultiStreamProjection<MemberActivity, Guid>
{
    public MemberActivityProjection()
    {
        // Every event tagged with a MemberId goes to the member the tag names, whichever stream it was appended
        // to and however it was tagged: the MemberJoined by a tag rule, the SpotBooked by a typed tag rule, and
        // the ClassCancelled by WithTag(). A ClassCancelled tagged with three members goes to all three
        IdentityFromTag<MemberId>();
    }

    public void Apply(MemberJoined e, MemberActivity activity)
    {
        activity.Name = e.Name;
        activity.MaxActiveBookings = e.MaxActiveBookings;
    }

    public void Apply(SpotBooked e, MemberActivity activity)
    {
        activity.SpotsBooked++;
        activity.ActiveBookings++;
    }

    public void Apply(ClassCancelled e, MemberActivity activity)
    {
        activity.ClassesCancelled++;
        activity.ActiveBookings--;
    }
}

#endregion
