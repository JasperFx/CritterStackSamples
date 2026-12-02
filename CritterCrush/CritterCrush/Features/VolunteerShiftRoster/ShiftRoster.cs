// Imported from an event model by `critterstack import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.VolunteerShiftRoster;

/// <summary>
/// the read model of ShiftRoster.
/// </summary>
public record ShiftRoster
{
    // A property, not a primary constructor: Marten reads a one-argument constructor on a projected type as
    // "build me from this event", and then tries to map ShiftId as an event type.
    public ShiftId Id { get; init; }

    /// <summary>How many sign-ups the roster holds. The board's event names no volunteer yet.</summary>
    public int SignUps { get; init; }

    // One roster per shift, from the shift's own stream: the first sign-up creates it, each later one adds to it.
    public static ShiftRoster Create(JasperFx.Events.IEvent<VolunteerSignedUpForShift> e)
        => new() { Id = new ShiftId(e.StreamId), SignUps = 1 };

    public ShiftRoster Apply(VolunteerSignedUpForShift e) => this with { SignUps = SignUps + 1 };
}
