// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.ShelterManagingListings;

/// <summary>
/// the command of UpdateListingStatus.
/// </summary>
public record UpdateListingStatus(DogListingId Id, string Status);

/// <summary>
/// emitted by UpdateListingStatus.
/// </summary>
public record ListingStatusUpdated;

/// <summary>
/// emitted by UpdateListingStatus.
/// </summary>
public record ListingStatusUpdateBlockedAdoptedRequiresApproval;

/// <summary>
/// emitted by UpdateListingStatus.
/// </summary>
public record ApplicationsCancelledForRemovedListing;

/// <summary>
/// emitted by UpdateListingStatus.
/// </summary>
public record ApplicantNotifiedOfListingChange;
