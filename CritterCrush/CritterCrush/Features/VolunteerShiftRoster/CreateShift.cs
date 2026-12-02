// Imported from an event model by `critterstack import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

namespace CritterCrush.VolunteerShiftRoster;

/// <summary>
/// the command of CreateShift.
/// </summary>
public record CreateShift;

/// <summary>
/// emitted by CreateShift.
/// consumed by OpenShifts.
/// </summary>
public record ShiftCreated;
