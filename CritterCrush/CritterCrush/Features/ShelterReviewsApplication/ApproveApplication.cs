// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.TheWouldBeAdopter;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of ApproveApplication.
/// </summary>
public record ApproveApplication(ApplicationId Id);

/// <summary>
/// emitted by ApproveApplication. It was ShelterManagingListings' inbound contract, which its ListingAdoption
/// projection reads: DogListingId is the field the board's queue shows on an application, and the listing needs it
/// to know the approval is about it.
/// </summary>
public record ApplicationApproved(DogListingId DogListingId);

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ApproveApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class ApproveApplicationEndpoint
{
    public static ProblemDetails Validate(ApproveApplication command, Application application)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/approve-application")]
    [EmptyResponse]
    public static ApplicationApproved? Post(ApproveApplication command, [WriteModel] Application application)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new ApplicationApproved(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Application?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: ApproveApplication");
    }
}
