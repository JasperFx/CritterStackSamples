// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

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
/// emitted by ReviewVolunteerApplication.
/// </summary>
public record VolunteerApplicationReviewed;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ReviewVolunteerApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class ReviewVolunteerApplicationEndpoint
{
    public static ProblemDetails Validate(ReviewVolunteerApplication command, VolunteerApplication volunteerApplication)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/review-volunteer-application")]
    [EmptyResponse]
    public static VolunteerApplicationReviewed? Post(
        ReviewVolunteerApplication command,
        [WriteModel] VolunteerApplication volunteerApplication)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new VolunteerApplicationReviewed(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter VolunteerApplication?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: ReviewVolunteerApplication");
    }
}
