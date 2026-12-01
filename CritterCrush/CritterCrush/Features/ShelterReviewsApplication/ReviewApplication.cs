// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheWouldBeAdopter;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of ReviewApplication: shelter staff pick a pending application up.
/// </summary>
public record ReviewApplication(ApplicationId Id);

/// <summary>
/// emitted by ReviewApplication. VolunteeringAndHomeChecks' RequestHomeCheck example gives it first: a home check is
/// asked for once an application is under review.
/// </summary>
public record ApplicationReviewed(DateTimeOffset ReviewedAt);

public static class ReviewApplicationEndpoint
{
    public static ProblemDetails Validate(Application application)
        => application.Status == ApplicationState.Pending
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "Only a pending application can be reviewed", Status = 400 };

    [WolverinePost("/api/review-application")]
    [EmptyResponse]
    public static ApplicationReviewed Post(ReviewApplication command, [WriteModel] Application application)
        => new(DateTimeOffset.UtcNow);
}
