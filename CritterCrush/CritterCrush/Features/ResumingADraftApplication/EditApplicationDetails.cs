// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ResumingADraftApplication;

/// <summary>
/// the command of EditApplicationDetails: the member refines a draft's free-text details before submitting. The board
/// names no field; the TheWouldBeAdopter note calls it the Draft's free-text Details.
/// </summary>
public record EditApplicationDetails(DraftApplicationId Id, string Details);

/// <summary>
/// emitted by EditApplicationDetails.
/// </summary>
public record ApplicationDetailsEdited(string Details);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing draft is Wolverine's own 404, before Validate runs.
/// </summary>
public static class EditApplicationDetailsEndpoint
{
    public static ProblemDetails Validate(DraftApplication draftApplication)
        => draftApplication.IsClosed
            ? new ProblemDetails { Detail = "This draft application is closed", Status = 400 }
            : WolverineContinue.NoProblems;

    [WolverinePost("/api/edit-application-details")]
    [EmptyResponse]
    public static ApplicationDetailsEdited Post(EditApplicationDetails command, [WriteModel] DraftApplication draftApplication)
        => new(command.Details);
}
