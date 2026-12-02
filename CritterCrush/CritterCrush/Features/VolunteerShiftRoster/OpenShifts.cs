// Imported from an event model by `critterstack import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.VolunteerShiftRoster;

/// <summary>
/// the read model of OpenShifts.
/// </summary>
public record OpenShifts
{
    // A property, not a primary constructor: Marten reads a one-argument constructor on a projected type as
    // "build me from this event", and then tries to map ShiftId as an event type.
    public ShiftId Id { get; init; }

    // One row per shift, from the shift's own stream, keyed by the stream's identity.
    public static OpenShifts Create(JasperFx.Events.IEvent<ShiftCreated> e) => new() { Id = new ShiftId(e.StreamId) };
}
