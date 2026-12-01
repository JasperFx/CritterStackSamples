// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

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

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'VerifyShelter'.
// It is yours now: the scaffold never writes to this class again.
public static class VerifyShelterHandler
{
    public static EventsToAppend Handle(VerifyShelter command, [WriteModel] Shelter shelter)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new EventsToAppend { new ShelterReverified(...), new ShelterVerified(...) };
        throw new NotImplementedException("TODO: VerifyShelter");
    }
}
