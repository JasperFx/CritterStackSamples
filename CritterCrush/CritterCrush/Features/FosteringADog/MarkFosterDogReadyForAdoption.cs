// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.FosteringADog;

/// <summary>
/// the command of MarkFosterDogReadyForAdoption.
/// </summary>
public record MarkFosterDogReadyForAdoption(FosterApplicationId Id);

/// <summary>
/// emitted by MarkFosterDogReadyForAdoption: the dog in foster may be applied for, though the caregiver keeps it
/// until the placement ends. The board cascades it into ShelterManagingListings (Update Listing Status -&gt;
/// Available), which is not built here.
/// </summary>
public record FosterDogMarkedReadyForAdoption(Guid DogListingId);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing application is Wolverine's own 404, before Validate runs.
/// </summary>
public static class MarkFosterDogReadyForAdoptionEndpoint
{
    public static ProblemDetails Validate(FosterApplication fosterApplication)
    {
        if (!fosterApplication.IsFostering)
            return new ProblemDetails { Detail = "No dog is in foster with this caregiver", Status = 400 };

        if (fosterApplication.MarkedReadyForAdoption)
            return new ProblemDetails { Detail = "This foster dog is already marked ready for adoption", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/mark-foster-dog-ready-for-adoption")]
    [EmptyResponse]
    public static FosterDogMarkedReadyForAdoption Post(MarkFosterDogReadyForAdoption command, [WriteModel] FosterApplication fosterApplication)
        => new(fosterApplication.DogListingId!.Value);
}
