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
/// the command of PlaceDogInFoster: an admin gives an approved caregiver a shelter's dog and proposes when to hand
/// it over. ShelterId and ProposedFor are not on the board; the handover appointment needs both.
/// </summary>
public record PlaceDogInFoster(Guid DogListingId, FosterApplicationId FosterApplicationId, Guid ShelterId, DateTimeOffset ProposedFor);

/// <summary>
/// emitted by PlaceDogInFoster: a dog went to a caregiver. PlacementId is minted here and becomes the handover
/// appointment's stream in BookingAppointments, which consumes this event. The board also cascades it into
/// ShelterManagingListings (Update Listing Status -&gt; InFoster), which is not built here.
/// </summary>
public record DogPlacedInFoster(Guid PlacementId, Guid DogListingId, Guid OwnerId, Guid ShelterId, DateTimeOffset ProposedFor);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing application is Wolverine's own 404, before Validate runs.
/// </summary>
public static class PlaceDogInFosterEndpoint
{
    public static ProblemDetails Validate(FosterApplication fosterApplication)
    {
        if (fosterApplication.Status != FosterApplicationStatus.Approved)
            return new ProblemDetails { Detail = "This caregiver has not been approved", Status = 400 };

        if (fosterApplication.IsFostering)
            return new ProblemDetails { Detail = "This caregiver is already fostering a dog", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/place-dog-in-foster")]
    [EmptyResponse]
    public static DogPlacedInFoster Post(PlaceDogInFoster command, [WriteModel] FosterApplication fosterApplication)
        // The placement gets its OWN identity. It cannot be the application's id: Marten's stream id space is
        // global across aggregate types, so the Appointment downstream would be claiming an id the
        // FosterApplication already owns.
        => new(Guid.CreateVersion7(), command.DogListingId, fosterApplication.ApplicantOwnerId, command.ShelterId, command.ProposedFor);
}
