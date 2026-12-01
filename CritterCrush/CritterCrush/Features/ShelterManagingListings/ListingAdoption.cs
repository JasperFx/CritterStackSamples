// Written by hand. The read model and its projection are the implementation; ApplicationApproved itself, which
// write-specs first stubbed here, now lives in ShelterReviewsApplication, the chapter that emits it.
// Nothing regenerates this file.

using System;
using CritterCrush;
using CritterCrush.ShelterReviewsApplication;
using JasperFx.Events;
using Marten.Events.Projections;

namespace CritterCrush.ShelterManagingListings;

/// <summary>
/// That a listing's application was approved (ShelterReviewsApplication's ApplicationApproved, on the application's
/// own stream), so the listing is adopted: the board's cascade from the approval into the listing's own status is
/// not built, so UpdateListingStatus reads this instead. One per listing.
/// </summary>
public class ListingAdoption
{
    public DogListingId Id { get; set; }
    public Guid ApplicationId { get; set; }
}

/// <summary>
/// Inline, so the approval is visible to the next status change in the same breath as it is appended.
/// </summary>
public class ListingAdoptionProjection : MultiStreamProjection<ListingAdoption, DogListingId>
{
    public ListingAdoptionProjection()
    {
        Identity<ApplicationApproved>(x => x.DogListingId);
    }

    public static ListingAdoption Create(IEvent<ApplicationApproved> e)
        => new() { Id = e.Data.DogListingId, ApplicationId = e.StreamId };
}
