// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.TheShelterRescueOrgSigningUp;

/// <summary>
/// the command of RequestShelterAccount: a rescue organisation asks for a shelter account, with its business
/// details and a utility bill as proof of address.
/// </summary>
public record RequestShelterAccount(string BusinessDetails, Guid UtilityBillDocumentId);

/// <summary>
/// emitted by RequestShelterAccount: the request awaits an admin's verification.
/// </summary>
public record ShelterAccountRequested(string BusinessDetails, Guid UtilityBillDocumentId);

/// <summary>The shelter gets its own identity, minted here, and the response says where to read it.</summary>
public static class RequestShelterAccountEndpoint
{
    [WolverinePost("/api/request-shelter-account")]
    public static (CreationResponse<ShelterId>, StartStream) Post(RequestShelterAccount command)
    {
        var id = new ShelterId(Guid.CreateVersion7());
        return (
            new CreationResponse<ShelterId>($"/api/shelters/{id.Value}", id),
            Storage.StartStream<Shelter>(id.Value,
                new ShelterAccountRequested(command.BusinessDetails, command.UtilityBillDocumentId)));
    }
}
