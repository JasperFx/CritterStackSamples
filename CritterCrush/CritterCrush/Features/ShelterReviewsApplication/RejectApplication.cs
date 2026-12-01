// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheWouldBeAdopter;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of RejectApplication.
/// </summary>
public record RejectApplication(ApplicationId Id, string Reason);

/// <summary>
/// emitted by RejectApplication. The board's Send Rejection Reason is not a command: the reason travels on this.
/// </summary>
public record ApplicationRejected(string RejectionReason);

public static class RejectApplicationEndpoint
{
    public static ProblemDetails Validate(Application application)
        => application.Status == ApplicationState.UnderReview
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "Only an application under review can be rejected", Status = 400 };

    [WolverinePost("/api/reject-application")]
    [EmptyResponse]
    public static ApplicationRejected Post(RejectApplication command, [WriteModel] Application application)
        => new(command.Reason);
}
