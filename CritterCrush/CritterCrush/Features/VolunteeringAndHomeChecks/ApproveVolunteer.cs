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
/// the command of ApproveVolunteer.
/// </summary>
public record ApproveVolunteer(VolunteerApplicationId Id);

/// <summary>
/// emitted by ApproveVolunteer: the applicant may now be assigned home checks.
/// </summary>
public record VolunteerApproved(DateTimeOffset ApprovedAt);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing appointment is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ApproveVolunteerEndpoint
{
    /// <summary>Approval follows a review: the state it requires, not the ones it excludes.</summary>
    public static ProblemDetails Validate(VolunteerApplication volunteerApplication)
        => volunteerApplication.Status == VolunteerApplicationStatus.Reviewed
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "This application has not been reviewed", Status = 400 };

    [WolverinePost("/api/approve-volunteer")]
    [EmptyResponse]
    public static VolunteerApproved Post(ApproveVolunteer command, [WriteModel] VolunteerApplication volunteerApplication)
        => new(DateTimeOffset.UtcNow);
}
