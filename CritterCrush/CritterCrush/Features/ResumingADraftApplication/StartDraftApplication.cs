// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CritterCrush;
using CritterCrush.TheShelterRescueOrgSigningUp;
using Marten;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.ResumingADraftApplication;

/// <summary>
/// the command of StartDraftApplication: a member starts a draft from a dog listing's detail page. The board names no
/// field; ApplicantOwnerId and DogListingId are whose draft it is and which dog it is for.
/// </summary>
public record StartDraftApplication(Guid ApplicantOwnerId, DogListingId DogListingId);

/// <summary>
/// emitted by StartDraftApplication. WasExisting is the board's: a new draft is never an existing one, so it is false
/// on every event; starting again for the same dog answers with the open draft and records nothing. DogName is the
/// listing's name when the draft starts, for the member's list of drafts.
/// </summary>
public record DraftApplicationStarted(Guid ApplicantOwnerId, DogListingId DogListingId, string DogName, bool WasExisting);

/// <summary>What the member gets back: the draft to carry on with, and whether it was one they already had.</summary>
public record DraftApplicationStart(DraftApplicationId Id, bool WasExisting);

/// <summary>The member's open drafts, read from the Inline DraftApplication snapshots, and the listing if it exists.</summary>
public record OpenDrafts(int Count, DraftApplicationId? ForThisDog, string DogName);

/// <summary>
/// The board's note: no gate on the listing, Resume checks it. The draft cap (the view's maxDraftApplications) is
/// the one refusal; a second start for the same dog returns the draft already open.
/// </summary>
public static class StartDraftApplicationEndpoint
{
    /// <summary>The board's maxDraftApplications.</summary>
    public const int MaxDraftApplications = 3;

    public static async Task<OpenDrafts> LoadAsync(StartDraftApplication command, IQuerySession session, CancellationToken token)
    {
        var open = await session.Query<DraftApplication>()
            .Where(x => x.ApplicantOwnerId == command.ApplicantOwnerId && x.Status == DraftApplicationStatus.Draft)
            .ToListAsync(token);

        var listing = await session.LoadAsync<DogListing>(command.DogListingId, token);

        return new OpenDrafts(
            open.Count,
            open.FirstOrDefault(x => x.DogListingId == command.DogListingId)?.Id,
            listing?.Name ?? string.Empty);
    }

    public static ProblemDetails Validate(StartDraftApplication command, OpenDrafts open)
        => open.ForThisDog is null && open.Count >= MaxDraftApplications
            ? new ProblemDetails { Detail = $"A member can have at most {MaxDraftApplications} draft applications", Status = 400 }
            : WolverineContinue.NoProblems;

    [WolverinePost("/api/start-draft-application")]
    public static (DraftApplicationStart, StartStream?) Post(StartDraftApplication command, OpenDrafts open)
    {
        if (open.ForThisDog is { } existing)
            return (new DraftApplicationStart(existing, true), null);

        var id = new DraftApplicationId(Guid.CreateVersion7());
        return (
            new DraftApplicationStart(id, false),
            Storage.StartStream<DraftApplication>(id.Value,
                new DraftApplicationStarted(command.ApplicantOwnerId, command.DogListingId, open.DogName, false)));
    }
}
