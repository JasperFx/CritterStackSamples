// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The read model is the generator's; its members, the folds and the query are the implementation.
// Nothing regenerates this file.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CritterCrush;
using CritterCrush.ShelterManagingListings;
using CritterCrush.TheShelterRescueOrgSigningUp;
using JasperFx.Events;
using Marten;
using Wolverine.Http;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// the read model of AdoptionListings: what a would-be adopter browses, one row per listing across every shelter,
/// folded from the listing's own stream and gone when the listing is removed. ShelterAccountId is the board's name for
/// the listing's shelter; the board deliberately shows no shelter name.
/// </summary>
public class AdoptionListings
{
    public DogListingId Id { get; set; }
    public DogListingId DogListingId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public ShelterId ShelterAccountId { get; set; }
    public string Status { get; set; } = string.Empty;

    public static AdoptionListings Create(IEvent<DogListingAdded> e) => new()
    {
        Id = new DogListingId(e.StreamId),
        DogListingId = new DogListingId(e.StreamId),
        Name = e.Data.Name,
        Breed = e.Data.Breed,
        ShelterAccountId = e.Data.ShelterId,
        Status = e.Data.Status.ToString()
    };

    public void Apply(DogListingEdited e)
    {
        Name = e.Name;
        Breed = e.Breed;
    }

    public void Apply(ListingStatusUpdated e) => Status = e.Status.ToString();

    public bool ShouldDelete(DogListingRemoved e) => true;
}

public static class BrowseAdoptionListingsEndpoint
{
    [WolverineGet("/api/adoption-listings")]
    public static Task<IReadOnlyList<AdoptionListings>> Get(IQuerySession session, CancellationToken token)
        => session.Query<AdoptionListings>().OrderBy(x => x.Name).ToListAsync(token);
}
