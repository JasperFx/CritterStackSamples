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
/// the command of SubmitAdditionalDetails: the applicant answers the reviewer's question. The board's step is the
/// applicant's, not the shelter's; Details is not on the board, the answer has to go somewhere.
/// </summary>
public record SubmitAdditionalDetails(ApplicationId Id, string Details);

/// <summary>
/// emitted by SubmitAdditionalDetails: the application is back under review.
/// </summary>
public record AdditionalDetailsSubmitted(string Details);

public static class SubmitAdditionalDetailsEndpoint
{
    /// <summary>An answer is taken while one was asked for, stale or not; a closed application takes none.</summary>
    public static ProblemDetails Validate(Application application)
        => application.Status is ApplicationState.ReturnedForAlteration or ApplicationState.Stale
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "No additional details were asked for", Status = 400 };

    [WolverinePost("/api/submit-additional-details")]
    [EmptyResponse]
    public static AdditionalDetailsSubmitted Post(SubmitAdditionalDetails command, [WriteModel] Application application)
        => new(command.Details);
}
