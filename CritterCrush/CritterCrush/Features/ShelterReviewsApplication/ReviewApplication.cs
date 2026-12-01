// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using CritterCrush.TheWouldBeAdopter;
using Microsoft.AspNetCore.Mvc;
using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of ReviewApplication.
/// </summary>
public record ReviewApplication;

/// <summary>
/// emitted by ReviewApplication. It was VolunteeringAndHomeChecks' stand-in, which RequestHomeCheck's example gives.
/// </summary>
public record ApplicationReviewed;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ReviewApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class ReviewApplicationEndpoint
{
    public static ProblemDetails Validate(ReviewApplication command, Application application)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/review-application")]
    [EmptyResponse]
    public static ApplicationReviewed? Post(ReviewApplication command, [WriteModel] Application application)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new ApplicationReviewed(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Application?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: ReviewApplication");
    }
}
