using JasperFx.Events;

namespace FitnessStudioDcb;

#region sample_fitness_studio_events

// Tagged by a [DcbTag] member: the event holds the class as a member of the tag type itself
public record ClassScheduled([property: DcbTag] ClassId Class, string Title, int Capacity);

// Tagged by a tag rule (Program.cs): the member is a plain Guid, which no [DcbTag] member could tag
public record MemberJoined(Guid Member, string Name, int MaxActiveBookings);

// Tagged both ways: [DcbTag] tags the class, a typed tag rule tags the member
public record SpotBooked([property: DcbTag] ClassId Class, Guid Member);

// [DcbTag] tags the class. CancelClassHandler also tags it, explicitly with WithTag(), with every member who
// was booked into the class: only that decision knows who they are
public record ClassCancelled([property: DcbTag] ClassId Class, string Reason);

#endregion
