// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDog;

/// <summary>
/// the command of ReviewSurrenderRequest: an admin reviews the request and proposes an intake at a shelter.
/// The board gives it no body; ShelterId and ProposedFor are what the intake appointment needs.
/// </summary>
public record ReviewSurrenderRequest(SurrenderId Id, Guid ShelterId, DateTimeOffset ProposedFor);

/// <summary>
/// emitted by ReviewSurrenderRequest: the request is under review and an intake visit is proposed. IntakeId is
/// minted here and becomes the intake appointment's stream in BookingAppointments, which consumes this event.
/// </summary>
public record SurrenderRequestReviewed(Guid IntakeId, Guid OwnerId, Guid ShelterId, DateTimeOffset ProposedFor);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing request is Wolverine's own 404, before Validate runs.
/// </summary>
public static class ReviewSurrenderRequestEndpoint
{
    /// <summary>A request is reviewed once, when it arrives.</summary>
    public static ProblemDetails Validate(Surrender surrender)
        => surrender.Status == SurrenderStatus.Requested
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "This surrender request has already been reviewed", Status = 400 };

    [WolverinePost("/api/review-surrender-request")]
    [EmptyResponse]
    public static SurrenderRequestReviewed Post(ReviewSurrenderRequest command, [WriteModel] Surrender surrender)
        // The intake gets its OWN identity. It cannot be the request's id: Marten's stream id space is global
        // across aggregate types, so the Appointment downstream would be claiming an id the Surrender owns.
        => new(Guid.CreateVersion7(), surrender.OwnerId, command.ShelterId, command.ProposedFor);
}
