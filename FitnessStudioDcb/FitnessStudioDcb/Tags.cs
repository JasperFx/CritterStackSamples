namespace FitnessStudioDcb;

#region sample_fitness_studio_tag_types

// The two DCB tag types: strong-typed identifiers wrapping one value. Program.cs registers both, and
// each gets its own tag table (mt_event_tag_studio_class, mt_event_tag_member)
public record ClassId(Guid Value);

public record MemberId(Guid Value);

#endregion
