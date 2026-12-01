// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.SurrenderingYourDog;

/// <summary>
/// the command of RequestDogSurrender.
/// </summary>
public record RequestDogSurrender(string DogName, string Breed, int AgeInMonths, string ReasonForSurrender, string TemperamentNotes, string HealthNotes);

/// <summary>
/// emitted by RequestDogSurrender.
/// consumed by SurrenderReviewQueue.
/// </summary>
public record DogSurrenderRequested;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RequestDogSurrender'.
// It is yours now: the scaffold never writes to this class again.
public static class RequestDogSurrenderEndpoint
{
    public static ProblemDetails Validate(RequestDogSurrender command)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/request-dog-surrender")]
    public static (CreationResponse<SurrenderId>, StartStream) Post(RequestDogSurrender command)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new SurrenderId(Guid.CreateVersion7());
        //     return (new CreationResponse<SurrenderId>($"/api/surrender/{id.Value}", id), Storage.StartStream<Surrender>(id.Value, new DogSurrenderRequested(...)));
        throw new NotImplementedException("TODO: RequestDogSurrender");
    }
}
