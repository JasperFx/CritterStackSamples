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
/// the command of ConvertFosterToAdoption: the caregiver asks to adopt the dog they are fostering.
/// </summary>
public record ConvertFosterToAdoption(FosterApplicationId Id);

/// <summary>
/// emitted by ConvertFosterToAdoption. The board cascades it into TheWouldBeAdopter (Submit Application), which is
/// not built here; the placement goes on until End Foster Placement resolves it.
/// </summary>
public record FosterConvertedToAdoption(Guid DogListingId, Guid OwnerId);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing application is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ConvertFosterToAdoptionEndpoint
{
    public static ProblemDetails Validate(FosterApplication fosterApplication)
    {
        if (!fosterApplication.IsFostering)
            return new ProblemDetails { Detail = "No dog is in foster with this caregiver", Status = 400 };

        if (fosterApplication.ConvertedToAdoption)
            return new ProblemDetails { Detail = "This foster is already being converted to an adoption", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/convert-foster-to-adoption")]
    [EmptyResponse]
    public static FosterConvertedToAdoption Post(ConvertFosterToAdoption command, [WriteModel] FosterApplication fosterApplication)
        => new(fosterApplication.DogListingId!.Value, fosterApplication.ApplicantOwnerId);
}
