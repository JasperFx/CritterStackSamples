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
public record OpenShifts(ShiftId Id)
{
    public static OpenShifts Create(ShiftCreated e)
    {
        // TODO: build the view from ShiftCreated, the first event it sees
        throw new NotImplementedException("TODO: OpenShifts from ShiftCreated");
    }
}
