// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheWouldBeAdopter;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of RequestAdditionalDetails: the reviewer returns the application to the applicant with a question.
/// </summary>
public record RequestAdditionalDetails(ApplicationId Id, string Reason);

/// <summary>
/// emitted by RequestAdditionalDetails. StaleAfterDays is when an unanswered request goes stale.
/// </summary>
public record AdditionalDetailsRequested(string Reason, int StaleAfterDays);

/// <summary>
/// The staleness clock starts here: the endpoint returns MarkApplicationStale delayed by StaleAfterDays, a scheduled
/// cascade committed with the event. When it comes due the applicant may have answered; the automation checks.
/// </summary>
public static class RequestAdditionalDetailsEndpoint
{
    /// <summary>The board's staleAfterDays.</summary>
    public const int StaleAfterDays = 15;

    public static ProblemDetails Validate(Application application)
        => application.Status == ApplicationState.UnderReview
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "Only an application under review can be returned for more details", Status = 400 };

    [WolverinePost("/api/request-additional-details")]
    [EmptyResponse]
    public static (EventsToAppend, OutgoingMessages) Post(RequestAdditionalDetails command, [WriteModel] Application application)
        => (
            new EventsToAppend { new AdditionalDetailsRequested(command.Reason, StaleAfterDays) },
            new OutgoingMessages { new MarkApplicationStale(command.Id).DelayedFor(TimeSpan.FromDays(StaleAfterDays)) });
}
