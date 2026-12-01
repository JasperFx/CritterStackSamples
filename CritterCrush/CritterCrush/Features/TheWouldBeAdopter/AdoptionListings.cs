// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.ShelterManagingListings;
using CritterCrush.TheShelterRescueOrgSigningUp;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// the read model of AdoptionListings.
/// </summary>
public record AdoptionListings(Guid Id, Guid DogListingId, string Name, string Breed, Guid ShelterAccountId)
{
    public static AdoptionListings Create(DogListingAdded e)
    {
        // TODO: build the view from DogListingAdded, the first event it sees
        throw new NotImplementedException("TODO: AdoptionListings from DogListingAdded");
    }

    public AdoptionListings Apply(DogListingEdited e)
    {
        // TODO: fold DogListingEdited into the view, as a copy: this with { ... }
        return this;
    }

    public AdoptionListings Apply(ListingStatusUpdated e)
    {
        // TODO: fold ListingStatusUpdated into the view, as a copy: this with { ... }
        return this;
    }

    public AdoptionListings Apply(DogListingRemoved e)
    {
        // TODO: fold DogListingRemoved into the view, as a copy: this with { ... }
        return this;
    }
}
