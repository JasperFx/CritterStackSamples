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
/// the command of ApplyToVolunteer.
/// </summary>
public record ApplyToVolunteer(Guid ApplicantOwnerId, string AreasOfInterest);

/// <summary>
/// emitted by ApplyToVolunteer: somebody asked to volunteer.
/// consumed by VolunteerApplicationsQueue.
/// </summary>
public record VolunteerApplicationSubmitted(Guid ApplicantOwnerId, string AreasOfInterest);

/// <summary>The application gets its own identity, minted here, and the response says where to read it.</summary>
public static class ApplyToVolunteerEndpoint
{
    [WolverinePost("/api/apply-to-volunteer")]
    public static (CreationResponse<VolunteerApplicationId>, StartStream) Post(ApplyToVolunteer command)
    {
        var id = new VolunteerApplicationId(Guid.CreateVersion7());
        return (
            new CreationResponse<VolunteerApplicationId>($"/api/volunteer-applications-queue/{id.Value}", id),
            Storage.StartStream<VolunteerApplication>(id.Value,
                new VolunteerApplicationSubmitted(command.ApplicantOwnerId, command.AreasOfInterest)));
    }
}
