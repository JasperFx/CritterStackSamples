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

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of RequestShelterAccount.
/// </summary>
public record RequestShelterAccount(string BusinessDetails, Guid UtilityBillDocumentId);

/// <summary>
/// emitted by RequestShelterAccount.
/// </summary>
public record ShelterAccountRequested;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'RequestShelterAccount'.
// It is yours now: the scaffold never writes to this class again.
public static class RequestShelterAccountEndpoint
{
    public static ProblemDetails Validate(RequestShelterAccount command)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/request-shelter-account")]
    public static (CreationResponse<ShelterId>, StartStream) Post(RequestShelterAccount command)
    {
        // Fill this in and delete the throw -- the shape is:
        //     var id = new ShelterId(Guid.CreateVersion7());
        //     return (new CreationResponse<ShelterId>($"/api/shelter/{id.Value}", id), Storage.StartStream<Shelter>(id.Value, new ShelterAccountRequested(...)));
        throw new NotImplementedException("TODO: RequestShelterAccount");
    }
}
