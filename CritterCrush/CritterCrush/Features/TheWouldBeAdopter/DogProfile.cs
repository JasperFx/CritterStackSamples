// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The read model is the generator's; its members, the folds and the query are the implementation.
// Nothing regenerates this file.

using System;
using CritterCrush;
using CritterCrush.ShelterManagingListings;
using CritterCrush.TheShelterRescueOrgSigningUp;
using JasperFx.Events;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// the read model of DogProfile: one listing's detail page, folded from the listing's own stream and gone when the
/// listing is removed. The board's bio is carried by no listing event yet (AddDogListing and EditDogListing name none),
/// so it stays empty until one does.
/// </summary>
public class DogProfile
{
    public DogListingId Id { get; set; }
    public DogListingId DogListingId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int AgeInMonths { get; set; }
    public string Bio { get; set; } = string.Empty;

    public static DogProfile Create(IEvent<DogListingAdded> e) => new()
    {
        Id = new DogListingId(e.StreamId),
        DogListingId = new DogListingId(e.StreamId),
        Name = e.Data.Name,
        AgeInMonths = e.Data.AgeInMonths
    };

    public void Apply(DogListingEdited e)
    {
        Name = e.Name;
        AgeInMonths = e.AgeInMonths;
    }

    public bool ShouldDelete(DogListingRemoved e) => true;
}

public static class GetDogProfileEndpoint
{
    [WolverineGet("/api/dog-profiles/{id}")]
    public static DogProfile Get([Entity(Required = true)] DogProfile profile) => profile;
}
