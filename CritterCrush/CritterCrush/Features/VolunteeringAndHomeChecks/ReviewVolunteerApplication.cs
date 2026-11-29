// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the command of ReviewVolunteerApplication.
/// </summary>
public record ReviewVolunteerApplication(VolunteerApplicationId Id);

/// <summary>
/// emitted by ReviewVolunteerApplication: an admin read the application and it now awaits a decision.
/// </summary>
public record VolunteerApplicationReviewed(DateTimeOffset ReviewedAt);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ReviewVolunteerApplicationEndpoint
{
    /// <summary>An application can be read until somebody decides it.</summary>
    public static ProblemDetails Validate(VolunteerApplication volunteerApplication)
        => volunteerApplication.IsDecided ? new ProblemDetails { Detail = "This application has already been decided", Status = 400 } : WolverineContinue.NoProblems;

    [WolverinePost("/api/review-volunteer-application")]
    [EmptyResponse]
    public static VolunteerApplicationReviewed Post(ReviewVolunteerApplication command, [WriteModel] VolunteerApplication volunteerApplication)
        => new(DateTimeOffset.UtcNow);
}
