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
/// the command of ReviewFosterApplication.
/// </summary>
public record ReviewFosterApplication(FosterApplicationId Id);

/// <summary>
/// emitted by ReviewFosterApplication: an admin read the application and it now awaits a decision.
/// </summary>
public record FosterApplicationReviewed(DateTimeOffset ReviewedAt);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing application is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ReviewFosterApplicationEndpoint
{
    /// <summary>An application can be read until somebody decides it.</summary>
    public static ProblemDetails Validate(FosterApplication fosterApplication)
        => fosterApplication.IsDecided
            ? new ProblemDetails { Detail = "This application has already been decided", Status = 400 }
            : WolverineContinue.NoProblems;

    [WolverinePost("/api/review-foster-application")]
    [EmptyResponse]
    public static FosterApplicationReviewed Post(ReviewFosterApplication command, [WriteModel] FosterApplication fosterApplication)
        => new(DateTimeOffset.UtcNow);
}
