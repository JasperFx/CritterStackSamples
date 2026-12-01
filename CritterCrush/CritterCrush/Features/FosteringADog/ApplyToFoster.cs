// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.FosteringADog;

/// <summary>
/// the command of ApplyToFoster. ApplicantOwnerId is the member applying; the board's queue shows it.
/// </summary>
public record ApplyToFoster(Guid ApplicantOwnerId, string HomeType, bool HasGarden, bool HasOtherPets, DateTimeOffset AvailableFrom);

/// <summary>
/// emitted by ApplyToFoster: a member asked to foster.
/// consumed by FosterApplicationsQueue.
/// </summary>
public record FosterApplicationSubmitted(Guid ApplicantOwnerId, string HomeType, bool HasGarden, bool HasOtherPets, DateTimeOffset AvailableFrom);

/// <summary>The application gets its own identity, minted here, and the response says where to read it.</summary>
public static class ApplyToFosterEndpoint
{
    [WolverinePost("/api/apply-to-foster")]
    public static (CreationResponse<FosterApplicationId>, StartStream) Post(ApplyToFoster command)
    {
        var id = new FosterApplicationId(Guid.CreateVersion7());
        return (
            new CreationResponse<FosterApplicationId>($"/api/foster-applications-queue/{id.Value}", id),
            Storage.StartStream<FosterApplication>(id.Value, new FosterApplicationSubmitted(
                command.ApplicantOwnerId, command.HomeType, command.HasGarden, command.HasOtherPets, command.AvailableFrom)));
    }
}
