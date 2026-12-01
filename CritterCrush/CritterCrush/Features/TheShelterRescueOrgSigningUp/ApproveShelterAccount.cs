// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of ApproveShelterAccount: an admin approves a flagged request without a further verification.
/// </summary>
public record ApproveShelterAccount(ShelterId Id);

/// <summary>
/// emitted by ApproveShelterAccount: the shelter account is active, by an admin's override.
/// </summary>
public record ShelterAccountCreatedAdminOverride;

/// <summary>The override is for a flagged request, while its issues are open or answered; anything else is a clean stop.</summary>
public static class ApproveShelterAccountHandler
{
    public static HandlerContinuation Validate(Shelter shelter)
        => shelter.IsFlagged ? HandlerContinuation.Continue : HandlerContinuation.Stop;

    public static ShelterAccountCreatedAdminOverride Handle(ApproveShelterAccount command, [WriteModel] Shelter shelter) => new();
}
