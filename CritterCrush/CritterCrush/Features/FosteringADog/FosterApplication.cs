// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.BookingAppointments;

namespace CritterCrush.FosteringADog;

/// <summary>
/// the stream started by ApplyToFoster.
/// the aggregate behind ReviewFosterApplication, ApproveFosterCaregiver, RejectFosterApplication, PlaceDogInFoster, MarkFosterDogReadyForAdoption, ConvertFosterToAdoption, EndFosterPlacement.
/// </summary>
public class FosterApplication
{
    public FosterApplicationId Id { get; set; }

    public void Apply(FosterApplicationSubmitted e)
    {
        // TODO: fold FosterApplicationSubmitted into the aggregate
    }

    public void Apply(FosterCaregiverApproved e)
    {
        // TODO: fold FosterCaregiverApproved into the aggregate
    }

    public void Apply(FosterConvertedToAdoption e)
    {
        // TODO: fold FosterConvertedToAdoption into the aggregate
    }

    public void Apply(FosterPlacementEnded e)
    {
        // TODO: fold FosterPlacementEnded into the aggregate
    }

    public void Apply(FosterDogMarkedReadyForAdoption e)
    {
        // TODO: fold FosterDogMarkedReadyForAdoption into the aggregate
    }

    public void Apply(DogPlacedInFoster e)
    {
        // TODO: fold DogPlacedInFoster into the aggregate
    }

    public void Apply(FosterApplicationRejected e)
    {
        // TODO: fold FosterApplicationRejected into the aggregate
    }

    public void Apply(FosterApplicationReviewed e)
    {
        // TODO: fold FosterApplicationReviewed into the aggregate
    }
}
