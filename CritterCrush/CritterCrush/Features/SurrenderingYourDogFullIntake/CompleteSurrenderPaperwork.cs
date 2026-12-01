// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.SurrenderingYourDog;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// the command of CompleteSurrenderPaperwork: the owner signs the legal transfer and proves ownership.
/// </summary>
public record CompleteSurrenderPaperwork(SurrenderId Id, bool LegalTransferSigned, string OwnershipProofType);

/// <summary>
/// emitted by CompleteSurrenderPaperwork.
/// </summary>
public record SurrenderPaperworkCompleted(bool LegalTransferSigned, string OwnershipProofType);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing surrender is Wolverine's own 404, before Validate runs.
/// </summary>
public static class CompleteSurrenderPaperworkEndpoint
{
    public static ProblemDetails Validate(CompleteSurrenderPaperwork command, Surrender surrender)
    {
        if (IntakeGuards.OpenIntake(surrender) is { } refused) return refused;

        if (surrender.PaperworkCompleted)
            return new ProblemDetails { Detail = "The surrender paperwork is already complete", Status = 400 };

        if (!command.LegalTransferSigned)
            return new ProblemDetails { Detail = "The legal transfer must be signed", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/complete-surrender-paperwork")]
    [EmptyResponse]
    public static SurrenderPaperworkCompleted Post(CompleteSurrenderPaperwork command, [WriteModel] Surrender surrender)
        => new(command.LegalTransferSigned, command.OwnershipProofType);
}
