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
/// the command of RejectFosterApplication.
/// </summary>
public record RejectFosterApplication(FosterApplicationId Id, string Reason);

/// <summary>
/// emitted by RejectFosterApplication: the applicant will not be fostering.
/// </summary>
public record FosterApplicationRejected(string Reason);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing application is Wolverine's own 404, before Validate runs.
/// </summary>
public static class RejectFosterApplicationEndpoint
{
    /// <summary>A decision is made once.</summary>
    public static ProblemDetails Validate(FosterApplication fosterApplication)
        => fosterApplication.IsDecided
            ? new ProblemDetails { Detail = "This application has already been decided", Status = 400 }
            : WolverineContinue.NoProblems;

    [WolverinePost("/api/reject-foster-application")]
    [EmptyResponse]
    public static FosterApplicationRejected Post(RejectFosterApplication command, [WriteModel] FosterApplication fosterApplication)
        => new(command.Reason);
}
