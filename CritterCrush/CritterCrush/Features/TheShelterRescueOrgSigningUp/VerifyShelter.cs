// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of VerifyShelter.
/// </summary>
public record VerifyShelter(ShelterId Id);

/// <summary>
/// emitted by VerifyShelter.
/// </summary>
public record ShelterReverified;

/// <summary>
/// emitted by VerifyShelter.
/// </summary>
public record ShelterVerified;
