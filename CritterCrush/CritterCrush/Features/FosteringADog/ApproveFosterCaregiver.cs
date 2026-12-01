// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.FosteringADog;

/// <summary>
/// the command of ApproveFosterCaregiver.
/// </summary>
public record ApproveFosterCaregiver(FosterApplicationId Id);

/// <summary>
/// emitted by ApproveFosterCaregiver: the applicant may now be given a dog to foster.
/// </summary>
public record FosterCaregiverApproved(DateTimeOffset ApprovedAt);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing application is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ApproveFosterCaregiverEndpoint
{
    /// <summary>Approval follows a review, and a decision is made once.</summary>
    public static ProblemDetails Validate(FosterApplication fosterApplication)
    {
        if (fosterApplication.IsDecided)
            return new ProblemDetails { Detail = "This application has already been decided", Status = 400 };

        if (fosterApplication.Status != FosterApplicationStatus.Reviewed)
            return new ProblemDetails { Detail = "This application has not been reviewed", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/approve-foster-caregiver")]
    [EmptyResponse]
    public static FosterCaregiverApproved Post(ApproveFosterCaregiver command, [WriteModel] FosterApplication fosterApplication)
        => new(DateTimeOffset.UtcNow);
}
