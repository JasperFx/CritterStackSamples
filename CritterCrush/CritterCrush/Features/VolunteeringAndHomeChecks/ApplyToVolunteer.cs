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

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the command of ApplyToVolunteer.
/// </summary>
public record ApplyToVolunteer(string AreasOfInterest);

/// <summary>
/// emitted by ApplyToVolunteer.
/// consumed by VolunteerApplicationsQueue.
/// </summary>
public record VolunteerApplicationSubmitted;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ApplyToVolunteer'.
// It is yours now: the scaffold never writes to this class again.
public static class ApplyToVolunteerEndpoint
{
    public static ProblemDetails Validate(ApplyToVolunteer command)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/apply-to-volunteer")]
    public static (CreationResponse<VolunteerApplicationId>, StartStream) Post(ApplyToVolunteer command)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new VolunteerApplicationId(Guid.CreateVersion7());
        //     return (new CreationResponse<VolunteerApplicationId>($"/api/volunteer-application/{id.Value}", id), Storage.StartStream<VolunteerApplication>(id.Value, new VolunteerApplicationSubmitted(...)));
        throw new NotImplementedException("TODO: ApplyToVolunteer");
    }
}
