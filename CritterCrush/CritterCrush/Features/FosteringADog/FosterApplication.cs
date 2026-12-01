// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.FosteringADog;

public enum FosterApplicationStatus
{
    Submitted,
    Reviewed,
    Approved,
    Rejected
}

/// <summary>
/// the stream started by ApplyToFoster.
/// the aggregate behind ReviewFosterApplication, ApproveFosterCaregiver, RejectFosterApplication, PlaceDogInFoster, MarkFosterDogReadyForAdoption, ConvertFosterToAdoption, EndFosterPlacement.
/// </summary>
/// <remarks>
/// One stream per caregiver's application, and the placements that application authorises. The board keeps the
/// dog's own status on its listing (ShelterManagingListings, not built here); this stream knows only which dog
/// the approved caregiver has now, if any.
/// </remarks>
public class FosterApplication
{
    public FosterApplicationId Id { get; set; }
    public Guid ApplicantOwnerId { get; set; }
    public FosterApplicationStatus Status { get; set; }

    /// <summary>The placement in progress, minted by PlaceDogInFoster; null between placements.</summary>
    public Guid? PlacementId { get; set; }
    public Guid? DogListingId { get; set; }
    public bool MarkedReadyForAdoption { get; set; }
    public bool ConvertedToAdoption { get; set; }

    /// <summary>The two terminal decisions. Both guards that say "already been decided" mean this.</summary>
    public bool IsDecided => Status is FosterApplicationStatus.Approved or FosterApplicationStatus.Rejected;

    public bool IsFostering => PlacementId.HasValue;

    public void Apply(FosterApplicationSubmitted e)
    {
        ApplicantOwnerId = e.ApplicantOwnerId;
        Status = FosterApplicationStatus.Submitted;
    }

    public void Apply(FosterApplicationReviewed e) => Status = FosterApplicationStatus.Reviewed;

    public void Apply(FosterCaregiverApproved e) => Status = FosterApplicationStatus.Approved;

    public void Apply(FosterApplicationRejected e) => Status = FosterApplicationStatus.Rejected;

    public void Apply(DogPlacedInFoster e)
    {
        // The generated specs arrange a placement on its own, with nothing approved first, so the caregiver is
        // taken from the event that carries it.
        ApplicantOwnerId = e.OwnerId;
        PlacementId = e.PlacementId;
        DogListingId = e.DogListingId;
        MarkedReadyForAdoption = false;
        ConvertedToAdoption = false;
    }

    public void Apply(FosterDogMarkedReadyForAdoption e) => MarkedReadyForAdoption = true;

    public void Apply(FosterConvertedToAdoption e) => ConvertedToAdoption = true;

    /// <summary>The caregiver stays approved and may take the next dog.</summary>
    public void Apply(FosterPlacementEnded e)
    {
        PlacementId = null;
        DogListingId = null;
        MarkedReadyForAdoption = false;
        ConvertedToAdoption = false;
    }
}

public static class GetFosterApplicationEndpoint
{
    [WolverineGet("/api/foster-applications/{id}")]
    public static FosterApplication Get([Entity(Required = true)] FosterApplication fosterApplication) => fosterApplication;
}
