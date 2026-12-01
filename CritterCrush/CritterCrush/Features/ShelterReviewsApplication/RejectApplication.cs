// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of RejectApplication.
/// </summary>
public record RejectApplication(ApplicationId Id, string Reason);

/// <summary>
/// emitted by RejectApplication.
/// </summary>
public record ApplicationRejected(string RejectionReason);
