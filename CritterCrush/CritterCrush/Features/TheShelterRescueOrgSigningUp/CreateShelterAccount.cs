// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of CreateShelterAccount: the shelter's staff create the account once it is verified.
/// </summary>
public record CreateShelterAccount(ShelterId Id);

/// <summary>
/// emitted by CreateShelterAccount: the shelter account is active.
/// </summary>
public record ShelterAccountCreated;

/// <summary>Only a verified request becomes an account; anything else is a clean stop.</summary>
public static class CreateShelterAccountHandler
{
    public static HandlerContinuation Validate(Shelter shelter)
        => shelter.Status == ShelterStatus.Verified ? HandlerContinuation.Continue : HandlerContinuation.Stop;

    public static ShelterAccountCreated Handle(CreateShelterAccount command, [WriteModel] Shelter shelter) => new();
}
