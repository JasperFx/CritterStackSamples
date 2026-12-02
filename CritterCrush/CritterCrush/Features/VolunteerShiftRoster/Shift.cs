// Imported from an event model by `critterstack import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.VolunteerShiftRoster;

/// <summary>
/// the stream started by CreateShift.
/// the aggregate behind SignUpForShift, CancelShiftSignup, CancelShift.
/// </summary>
public class Shift
{
    public ShiftId Id { get; set; }

    /// <summary>How many sign-ups the shift has recorded. The board's events name no volunteer yet.</summary>
    public int SignUps { get; set; }

    public void Apply(ShiftCreated e)
    {
        // ShiftCreated carries no fields on the board: nothing to fold but the stream's existence.
    }

    public void Apply(ShiftCancelled e)
    {
        // TODO: fold ShiftCancelled into the aggregate
    }

    public void Apply(ShiftSignupCancelled e)
    {
        // TODO: fold ShiftSignupCancelled into the aggregate
    }

    public void Apply(VolunteerSignedUpForShift e) => SignUps++;
}
