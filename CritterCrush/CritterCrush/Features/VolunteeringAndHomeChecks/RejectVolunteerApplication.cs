// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the command of RejectVolunteerApplication.
/// </summary>
public record RejectVolunteerApplication(VolunteerApplicationId Id, string Reason);

/// <summary>
/// emitted by RejectVolunteerApplication: the applicant will not be volunteering.
/// </summary>
public record VolunteerApplicationRejected(string Reason);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class RejectVolunteerApplicationEndpoint
{
    /// <summary>A decision is made once.</summary>
    public static ProblemDetails Validate(VolunteerApplication volunteerApplication)
        => volunteerApplication.IsDecided ? new ProblemDetails { Detail = "This application has already been decided", Status = 400 } : WolverineContinue.NoProblems;

    [WolverinePost("/api/reject-volunteer-application")]
    [EmptyResponse]
    public static VolunteerApplicationRejected Post(RejectVolunteerApplication command, [WriteModel] VolunteerApplication volunteerApplication)
        => new(command.Reason);
}
