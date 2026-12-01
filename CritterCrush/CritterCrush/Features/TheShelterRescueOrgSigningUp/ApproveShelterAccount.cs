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
/// the command of ApproveShelterAccount.
/// </summary>
public record ApproveShelterAccount(ShelterId Id);

/// <summary>
/// emitted by ApproveShelterAccount.
/// </summary>
public record ShelterAccountCreatedAdminOverride;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ApproveShelterAccount'.
// It is yours now: the scaffold never writes to this class again.
public static class ApproveShelterAccountHandler
{
    public static ShelterAccountCreatedAdminOverride? Handle(
        ApproveShelterAccount command,
        [WriteModel] Shelter shelter)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new ShelterAccountCreatedAdminOverride(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Shelter?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: ApproveShelterAccount");
    }
}
