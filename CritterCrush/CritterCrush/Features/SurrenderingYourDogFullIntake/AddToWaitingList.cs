// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Marten;
using CritterCrush.SurrenderingYourDog;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.SurrenderingYourDogFullIntake;

/// <summary>
/// the command of AddToWaitingList: the dog waits for an intake slot. The board's surrenderRequestId is the Id.
/// </summary>
public record AddToWaitingList(SurrenderId Id);

/// <summary>
/// emitted by AddToWaitingList: the dog's place in the shelter's queue, counting itself.
/// </summary>
public record AddedToWaitingList(int WaitlistPosition);

/// <summary>
/// The endpoint IS the handler: one transaction, honest status codes. Validate refuses with a 400 and the
/// reason; a missing surrender is Wolverine's own 404, before Validate runs.
/// </summary>
public static class AddToWaitingListEndpoint
{
    public static ProblemDetails Validate(Surrender surrender)
    {
        if (IntakeGuards.OpenIntake(surrender) is { } refused) return refused;

        if (surrender.IntakeAppointmentDate is not null)
            return new ProblemDetails { Detail = "This intake already has an appointment", Status = 400 };

        if (surrender.IsOnWaitingList)
            return new ProblemDetails { Detail = "This dog is already on the waiting list", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    /// <summary>The position counts the shelter's other surrenders still waiting, read from the Inline snapshots.</summary>
    public static async Task<WaitingAhead> LoadAsync(Surrender surrender, IQuerySession session, CancellationToken token)
    {
        var ahead = await session.Query<Surrender>()
            .Where(x => x.ShelterId == surrender.ShelterId && x.Id != surrender.Id)
            .Where(x => x.WaitlistPosition != null && x.IntakeAppointmentDate == null)
            .CountAsync(token);

        return new WaitingAhead(ahead);
    }

    [WolverinePost("/api/add-to-waiting-list")]
    [EmptyResponse]
    public static AddedToWaitingList Post(AddToWaitingList command, [WriteModel] Surrender surrender, WaitingAhead waiting)
        => new(waiting.Count + 1);
}

/// <summary>How many of the shelter's surrendered dogs are on the waiting list already.</summary>
public record WaitingAhead(int Count);
