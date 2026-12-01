// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of VerifyShelter: an admin verifies the request. The board draws no screen for it, so it is a
/// message the admin tooling sends.
/// </summary>
public record VerifyShelter(ShelterId Id);

/// <summary>
/// emitted by VerifyShelter: a request that was resubmitted after verification issues has now passed.
/// </summary>
public record ShelterReverified;

/// <summary>
/// emitted by VerifyShelter: a request passed verification the first time.
/// </summary>
public record ShelterVerified;

/// <summary>
/// One command, two outcomes, chosen by the request's history: the board draws Verify Shelter twice, once
/// after a resubmission and once after a first request. A request not awaiting verification is a clean stop.
/// </summary>
public static class VerifyShelterHandler
{
    public static HandlerContinuation Validate(Shelter shelter)
        => shelter.IsAwaitingVerification ? HandlerContinuation.Continue : HandlerContinuation.Stop;

    public static EventsToAppend Handle(VerifyShelter command, [WriteModel] Shelter shelter)
        => shelter.Status == ShelterStatus.Resubmitted
            ? new EventsToAppend { new ShelterReverified() }
            : new EventsToAppend { new ShelterVerified() };
}
