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

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of ResubmitShelterAccountRequest.
/// </summary>
public record ResubmitShelterAccountRequest(ShelterId Id);

/// <summary>
/// emitted by ResubmitShelterAccountRequest.
/// </summary>
public record ShelterAccountRequestResubmitted;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'ResubmitShelterAccountRequest'.
// It is yours now: the scaffold never writes to this class again.
public static class ResubmitShelterAccountRequestEndpoint
{
    public static ProblemDetails Validate(ResubmitShelterAccountRequest command, Shelter shelter)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/resubmit-shelter-account-request")]
    [EmptyResponse]
    public static ShelterAccountRequestResubmitted? Post(
        ResubmitShelterAccountRequest command,
        [WriteModel] Shelter shelter)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new ShelterAccountRequestResubmitted(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Shelter?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: ResubmitShelterAccountRequest");
    }
}
