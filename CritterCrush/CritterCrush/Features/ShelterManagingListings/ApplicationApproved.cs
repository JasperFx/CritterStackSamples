// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The stub is write-specs' own; the field, the read model and its projection are the implementation.
// Nothing regenerates this file.

using System;
using CritterCrush;
using JasperFx.Events;
using Marten.Events.Projections;

namespace CritterCrush.ShelterManagingListings;

/// <summary>
/// ShelterReviewsApplication's event, which is not built here: an adoption application for a listing was approved.
/// It is the inbound contract this chapter reads, kept beside the slice that reads it, and it lives on that
/// chapter's Application stream, not the listing's. DogListingId is the field the board's queue shows on an
/// application; the listing needs it to know the approval is about it.
/// </summary>
public record ApplicationApproved(DogListingId DogListingId);

/// <summary>
/// That a listing's application was approved, so the listing is adopted: the board's cascade from the approval
/// into the listing's own status is not built, so UpdateListingStatus reads this instead. One per listing.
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
