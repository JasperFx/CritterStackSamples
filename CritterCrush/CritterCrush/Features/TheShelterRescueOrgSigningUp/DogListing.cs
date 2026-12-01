// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.ShelterManagingListings;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the stream started by AddDogListing, EditDogListing, RemoveDogListing.
/// the aggregate behind UpdateListingStatus.
/// </summary>
public class DogListing
{
    public DogListingId Id { get; set; }

    public void Apply(DogListingAdded e)
    {
        // TODO: fold DogListingAdded into the aggregate
    }

    public void Apply(DogListingEdited e)
    {
        // TODO: fold DogListingEdited into the aggregate
    }

    public void Apply(DogListingRemoved e)
    {
        // TODO: fold DogListingRemoved into the aggregate
    }

    public void Apply(ListingStatusUpdated e)
    {
        // TODO: fold ListingStatusUpdated into the aggregate
    }

    public void Apply(ListingStatusUpdateBlockedAdoptedRequiresApproval e)
    {
        // TODO: fold ListingStatusUpdateBlockedAdoptedRequiresApproval into the aggregate
    }
}
