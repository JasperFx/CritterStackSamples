// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the command of RequestHomeCheck: an admin asks for a home check on an adoption application.
/// </summary>
public record RequestHomeCheck(Guid ApplicationId, Guid OwnerId, Guid ShelterId);

/// <summary>
/// emitted by RequestHomeCheck: a home check is needed and awaits a volunteer.
/// </summary>
public record HomeCheckRequested(Guid ApplicationId, Guid OwnerId, Guid ShelterId);

/// <summary>The home check gets its own identity, minted here, and the response says where to read it.</summary>
public static class RequestHomeCheckEndpoint
{
    [WolverinePost("/api/request-home-check")]
    public static (CreationResponse<HomeCheckId>, StartStream) Post(RequestHomeCheck command)
    {
        var id = new HomeCheckId(Guid.CreateVersion7());
        return (
            new CreationResponse<HomeCheckId>($"/api/home-checks/{id.Value}", id),
            Storage.StartStream<HomeCheck>(id.Value,
                new HomeCheckRequested(command.ApplicationId, command.OwnerId, command.ShelterId)));
    }
}
