// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using JasperFx.Events;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the command of AcceptHomeCheckAssignment.
/// </summary>
public record AcceptHomeCheckAssignment(HomeCheckId HomeCheckId, VolunteerApplicationId VolunteerApplicationId);

/// <summary>
/// emitted by AcceptHomeCheckAssignment.
/// </summary>
public record HomeCheckAssignmentAccepted;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'AcceptHomeCheckAssignment'.
// It is yours now: the scaffold never writes to this class again.
public static class AcceptHomeCheckAssignmentEndpoint
{
    public static ProblemDetails Validate(AcceptHomeCheckAssignment command)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/accept-home-check-assignment")]
    public static void Post(
        AcceptHomeCheckAssignment command,
        [WriteModel(nameof(AcceptHomeCheckAssignment.HomeCheckId))]
        IEventStream<HomeCheck> homeCheckStream,
        [WriteModel(nameof(AcceptHomeCheckAssignment.VolunteerApplicationId))]
        IEventStream<VolunteerApplication> volunteerApplicationStream)
    {
        // Fill this in and delete the throw -- the shape is:
        // Append each event to the stream it belongs to:
        //     homeCheckStream.AppendOne(new HomeCheckAssignmentAccepted(...));   // or volunteerApplicationStream
        throw new NotImplementedException("TODO: AcceptHomeCheckAssignment");
    }
}
