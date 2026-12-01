// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of RejectShelterApplication: an admin rejects a flagged request, with a reason.
/// </summary>
public record RejectShelterApplication(ShelterId Id, string Reason);

/// <summary>
/// emitted by RejectShelterApplication: the request is closed.
/// </summary>
public record ShelterApplicationRejected(string Reason);

/// <summary>A rejection, like the override, is for a flagged request; anything else is a clean stop.</summary>
public static class RejectShelterApplicationHandler
{
    public static HandlerContinuation Validate(Shelter shelter)
        => shelter.IsFlagged ? HandlerContinuation.Continue : HandlerContinuation.Stop;

    public static ShelterApplicationRejected Handle(RejectShelterApplication command, [WriteModel] Shelter shelter)
        => new(command.Reason);
}
