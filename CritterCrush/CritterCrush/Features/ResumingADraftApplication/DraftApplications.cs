// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CritterCrush;
using JasperFx.Events;
using Marten;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.ResumingADraftApplication;

/// <summary>
/// the read model of DraftApplications: one row per draft, folded from the draft's own stream, so it is a single-stream
/// snapshot keyed by the stream's identity (Snapshot&lt;T&gt; in Program.cs). ApplicationId is the board's name for
/// the draft; ApplicantOwnerId is what the member's own list selects by. LastEditedAt is the last event's time.
/// </summary>
public class DraftApplications
{
    public DraftApplicationId Id { get; set; }
    public int MaxDraftApplications { get; set; } = StartDraftApplicationEndpoint.MaxDraftApplications;
    public DraftApplicationId ApplicationId { get; set; }
    public Guid ApplicantOwnerId { get; set; }
    public DogListingId DogListingId { get; set; }
    public string DogName { get; set; } = string.Empty;
    public DateTimeOffset LastEditedAt { get; set; }
    public string Status { get; set; } = string.Empty;

    public static DraftApplications Create(IEvent<DraftApplicationStarted> e) => new()
    {
        Id = new DraftApplicationId(e.StreamId),
        ApplicationId = new DraftApplicationId(e.StreamId),
        ApplicantOwnerId = e.Data.ApplicantOwnerId,
        DogListingId = e.Data.DogListingId,
        DogName = e.Data.DogName,
        LastEditedAt = e.Timestamp,
        Status = nameof(DraftApplicationStatus.Draft)
    };

    public void Apply(IEvent<DraftApplicationResumed> e) => Status = e.Data.Status.ToString();

    public void Apply(IEvent<DraftApplicationClosedDogNoLongerAvailable> e) => Status = e.Data.Status.ToString();

    public void Apply(IEvent<ApplicationDetailsEdited> e) => LastEditedAt = e.Timestamp;
}

/// <summary>The board's "View Draft Applications": the member's own drafts, read straight off the view.</summary>
public static class GetDraftApplicationsEndpoint
{
    [WolverineGet("/api/members/{ownerId}/draft-applications")]
    public static Task<IReadOnlyList<DraftApplications>> Get(Guid ownerId, IQuerySession session, CancellationToken token)
        => session.Query<DraftApplications>()
            .Where(x => x.ApplicantOwnerId == ownerId)
            .OrderByDescending(x => x.LastEditedAt)
            .ToListAsync(token);

    [WolverineGet("/api/draft-applications/{id}")]
    public static DraftApplications GetOne([Entity(Required = true)] DraftApplications row) => row;
}
