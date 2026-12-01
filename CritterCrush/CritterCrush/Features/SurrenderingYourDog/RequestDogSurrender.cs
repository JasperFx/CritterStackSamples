// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.SurrenderingYourDog;

/// <summary>
/// the command of RequestDogSurrender. OwnerId is the member surrendering their own dog; the board's queue shows it.
/// </summary>
public record RequestDogSurrender(Guid OwnerId, string DogName, string Breed, int AgeInMonths, string ReasonForSurrender, string TemperamentNotes, string HealthNotes);

/// <summary>
/// emitted by RequestDogSurrender: a member asked a shelter to take their dog.
/// consumed by SurrenderReviewQueue.
/// </summary>
public record DogSurrenderRequested(Guid OwnerId, string DogName, string Breed, int AgeInMonths, string ReasonForSurrender, string TemperamentNotes, string HealthNotes);

/// <summary>The request gets its own identity, minted here, and the response says where to read it.</summary>
public static class RequestDogSurrenderEndpoint
{
    [WolverinePost("/api/request-dog-surrender")]
    public static (CreationResponse<SurrenderId>, StartStream) Post(RequestDogSurrender command)
    {
        var id = new SurrenderId(Guid.CreateVersion7());
        return (
            new CreationResponse<SurrenderId>($"/api/surrender-review-queue/{id.Value}", id),
            Storage.StartStream<Surrender>(id.Value, new DogSurrenderRequested(
                command.OwnerId, command.DogName, command.Breed, command.AgeInMonths,
                command.ReasonForSurrender, command.TemperamentNotes, command.HealthNotes)));
    }
}
