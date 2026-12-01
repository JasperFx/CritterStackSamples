// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of ApproveApplication.
/// </summary>
public record ApproveApplication(ApplicationId Id);

/// <summary>
/// emitted by ApproveApplication. It was ShelterManagingListings' inbound contract, which its ListingAdoption
/// projection reads: DogListingId is the field the board's queue shows on an application, and the listing needs it
/// to know the approval is about it.
/// </summary>
public record ApplicationApproved(DogListingId DogListingId);
