// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// the command of PaySurrenderFee.
/// </summary>
public record PaySurrenderFee(SurrenderId Id, Guid SurrenderRequestId, int FeeAmount, bool FeeWaived);

/// <summary>
/// emitted by PaySurrenderFee.
/// </summary>
public record SurrenderFeePaid(int FeeAmount, bool FeeWaived);
