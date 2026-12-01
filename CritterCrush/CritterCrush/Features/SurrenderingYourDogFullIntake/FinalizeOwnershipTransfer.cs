// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// the command of FinalizeOwnershipTransfer.
/// </summary>
public record FinalizeOwnershipTransfer(SurrenderId Id, Guid SurrenderRequestId, Guid DogId, ShelterId ShelterId);

/// <summary>
/// emitted by FinalizeOwnershipTransfer.
/// </summary>
public record OwnershipTransferred(Guid PreviousOwnerId, DateTimeOffset TransferredAt);
