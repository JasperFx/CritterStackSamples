// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using System.Threading;
using System.Threading.Tasks;
using CritterCrush.SurrenderingYourDogFullIntake;
using CritterCrush.TheShelterRescueOrgSigningUp;
using Marten;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDog;

/// <summary>
/// the command of AcceptDogSurrender.
/// </summary>
public record AcceptDogSurrender(SurrenderId Id);

/// <summary>
/// emitted by AcceptDogSurrender: the shelter takes the dog. The board cascades it into ShelterManagingListings
/// (Add Dog Listing, status NotReadyYet), which is not built here. IntakeMode is the shelter's setting when it accepted
/// (SurrenderingYourDogFullIntake): Simple closes the request, as before; FullIntake opens the in-progress intake.
/// </summary>
public record DogSurrenderAccepted(DateTimeOffset AcceptedAt, SurrenderIntakeMode IntakeMode = SurrenderIntakeMode.Simple);

/// <summary>The reviewing shelter's surrender intake mode; Simple when it set none, or the request names no shelter.</summary>
public record ShelterIntakeMode(SurrenderIntakeMode Mode);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing request is Wolverine's own 404, before Validate runs.
/// </summary>
public static class AcceptDogSurrenderEndpoint
{
    /// <summary>Accepted after a review, or after the details asked for came in: not while they are awaited.</summary>
    public static ProblemDetails Validate(Surrender surrender)
    {
        if (surrender.IsDecided)
            return new ProblemDetails { Detail = "This surrender request has already been decided", Status = 400 };

        if (surrender.Status == SurrenderStatus.AdditionalDetailsRequested)
            return new ProblemDetails { Detail = "This surrender request is waiting on additional details", Status = 400 };

        if (!surrender.IsReadyForDecision)
            return new ProblemDetails { Detail = "This surrender request has not been reviewed", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    /// <summary>The mode belongs to the shelter the review proposed the intake at.</summary>
    public static async Task<ShelterIntakeMode> LoadAsync(Surrender surrender, IQuerySession session, CancellationToken token)
    {
        if (surrender.ShelterId is not { } shelterId) return new ShelterIntakeMode(SurrenderIntakeMode.Simple);

        var shelter = await session.LoadAsync<Shelter>(new ShelterId(shelterId), token);
        return new ShelterIntakeMode(shelter?.SurrenderIntakeMode ?? SurrenderIntakeMode.Simple);
    }

    [WolverinePost("/api/accept-dog-surrender")]
    [EmptyResponse]
    public static DogSurrenderAccepted Post(AcceptDogSurrender command, [WriteModel] Surrender surrender, ShelterIntakeMode shelter)
        => new(DateTimeOffset.UtcNow, shelter.Mode);
}
