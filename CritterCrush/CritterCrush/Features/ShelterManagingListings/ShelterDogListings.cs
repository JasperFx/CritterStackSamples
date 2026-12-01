// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CritterCrush;
using CritterCrush.TheShelterRescueOrgSigningUp;
using JasperFx.Events;
using Marten;
using Wolverine.Http;

namespace CritterCrush.ShelterManagingListings;

/// <summary>
/// the read model of ShelterDogListings: one row per listing, folded from that listing's own stream, so it is a
/// single-stream snapshot keyed by the stream's identity (Snapshot&lt;T&gt; in Program.cs). ShelterId is what the
/// shelter's page selects by; a removed listing's row is deleted.
/// </summary>
public class ShelterDogListings
{
    public DogListingId Id { get; set; }
    public DogListingId DogListingId { get; set; }
    public ShelterId ShelterId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public int AgeInMonths { get; set; }
    public string Status { get; set; } = string.Empty;

    public static ShelterDogListings Create(IEvent<DogListingAdded> e) => new()
    {
        Id = new DogListingId(e.StreamId),
        DogListingId = new DogListingId(e.StreamId),
        ShelterId = e.Data.ShelterId,
        Name = e.Data.Name,
        Breed = e.Data.Breed,
        AgeInMonths = e.Data.AgeInMonths,
        Status = e.Data.Status.ToString()
    };

    public void Apply(DogListingEdited e)
    {
        Name = e.Name;
        Breed = e.Breed;
        AgeInMonths = e.AgeInMonths;
    }

    public void Apply(ListingStatusUpdated e) => Status = e.Status.ToString();

    public bool ShouldDelete(DogListingRemoved e) => true;
}

/// <summary>The board's "View Dog Listings": a shelter's listings, read straight off the view.</summary>
public static class GetShelterDogListingsEndpoint
{
    [WolverineGet("/api/shelters/{shelterId}/dog-listings")]
    public static Task<IReadOnlyList<ShelterDogListings>> Get(Guid shelterId, IQuerySession session, CancellationToken token)
    {
        var shelter = new ShelterId(shelterId);
        return session.Query<ShelterDogListings>()
            .Where(x => x.ShelterId == shelter)
            .OrderBy(x => x.Name)
            .ToListAsync(token);
    }
}
