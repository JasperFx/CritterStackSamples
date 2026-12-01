// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of SubmitAdditionalDetails.
/// </summary>
public record SubmitAdditionalDetails(ApplicationId Id);

/// <summary>
/// emitted by SubmitAdditionalDetails.
/// </summary>
public record AdditionalDetailsSubmitted;
