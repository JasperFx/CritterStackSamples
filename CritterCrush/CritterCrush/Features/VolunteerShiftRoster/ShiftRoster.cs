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
public record ShiftRoster(ShiftId Id)
{
    public static ShiftRoster Create(VolunteerSignedUpForShift e)
    {
        // TODO: build the view from VolunteerSignedUpForShift, the first event it sees
        throw new NotImplementedException("TODO: ShiftRoster from VolunteerSignedUpForShift");
    }
}
