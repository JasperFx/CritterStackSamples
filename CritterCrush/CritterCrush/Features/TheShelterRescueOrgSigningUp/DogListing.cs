// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.ShelterManagingListings;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// The board's listing statuses, in its order: Available is the zero value, as the board's own note on
/// DogListing.Status has it. Adopted is reached only through ShelterReviewsApplication's approval.
/// </summary>
public enum DogListingStatus
{
    Available,
    NotReadyYet,
    InFoster,
    PendingAdoption,
    Adopted
}

/// <summary>
/// the stream started by AddDogListing: one dog a shelter lists, its own stream, with the shelter's id as a field.
/// the aggregate behind EditDogListing, RemoveDogListing, UpdateListingStatus.
/// </summary>
public class DogListing
{
    public DogListingId Id { get; set; }
    public ShelterId ShelterId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public int AgeInMonths { get; set; }
    public DogListingStatus Status { get; set; }
    public bool IsRemoved { get; set; }

    public void Apply(DogListingAdded e)
    {
        ShelterId = e.ShelterId;
        Name = e.Name;
        Breed = e.Breed;
        AgeInMonths = e.AgeInMonths;
        Status = e.Status;
    }

    public void Apply(DogListingEdited e)
    {
        Name = e.Name;
        Breed = e.Breed;
        AgeInMonths = e.AgeInMonths;
    }

    public void Apply(DogListingRemoved e) => IsRemoved = true;

    public void Apply(ListingStatusUpdated e) => Status = e.Status;

    /// <summary>A blocked change is recorded on the stream and changes nothing.</summary>
    public void Apply(ListingStatusUpdateBlockedAdoptedRequiresApproval e)
    {
    }
}

public static class GetDogListingEndpoint
{
    [WolverineGet("/api/dog-listings/{id}")]
    public static DogListing Get([Entity(Required = true)] DogListing listing) => listing;
}
