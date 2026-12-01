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
/// the command of EndFosterPlacement. The board names the reasons MovedToNewFoster, ReturnedToShelter and
/// AdoptedByFosterCaregiver.
/// </summary>
public record EndFosterPlacement(FosterApplicationId Id, string Reason);

/// <summary>
/// emitted by EndFosterPlacement: the dog has left this caregiver, who may take the next one.
/// </summary>
public record FosterPlacementEnded(Guid DogListingId, string Reason);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing application is Wolverine's own 404, before Validate runs.
/// </summary>
public static class EndFosterPlacementEndpoint
{
    public static ProblemDetails Validate(FosterApplication fosterApplication)
        => fosterApplication.IsFostering
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "No dog is in foster with this caregiver", Status = 400 };

    [WolverinePost("/api/end-foster-placement")]
    [EmptyResponse]
    public static FosterPlacementEnded Post(EndFosterPlacement command, [WriteModel] FosterApplication fosterApplication)
        => new(fosterApplication.DogListingId!.Value, command.Reason);
}
