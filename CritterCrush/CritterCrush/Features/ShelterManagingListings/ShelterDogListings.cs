// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.TheShelterRescueOrgSigningUp;

namespace CritterCrush.ShelterManagingListings;

/// <summary>
/// the read model of ShelterDogListings.
/// </summary>
public record ShelterDogListings(Guid Id, DogListingId DogListingId, string Name, string Breed, int AgeInMonths, string Status)
{
    public static ShelterDogListings Create(DogListingAdded e)
    {
        // TODO: build the view from DogListingAdded, the first event it sees
        throw new NotImplementedException("TODO: ShelterDogListings from DogListingAdded");
    }

    public ShelterDogListings Apply(DogListingEdited e)
    {
        // TODO: fold DogListingEdited into the view, as a copy: this with { ... }
        return this;
    }

    public ShelterDogListings Apply(ListingStatusUpdated e)
    {
        // TODO: fold ListingStatusUpdated into the view, as a copy: this with { ... }
        return this;
    }

    public ShelterDogListings Apply(DogListingRemoved e)
    {
        // TODO: fold DogListingRemoved into the view, as a copy: this with { ... }
        return this;
    }
}
