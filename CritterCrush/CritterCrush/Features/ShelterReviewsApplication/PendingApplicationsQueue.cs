// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The read model is the generator's; its members, the folds and the queries are the implementation.
// Nothing regenerates this file.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CritterCrush.CheckingApplicationStatus;
using CritterCrush.TheWouldBeAdopter;
using JasperFx.Events;
using Marten;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the read model of PendingApplicationsQueue: the shelter's review queue, one row per submitted application, keyed
/// by its identity, as the three earlier admin queues are. A submission refused at the limit never gets a row.
/// </summary>
public class PendingApplicationsQueue
{
    public ApplicationId Id { get; set; }
    public ApplicationId ApplicationId { get; set; }
    public DogListingId DogListingId { get; set; }
    public Guid ApplicantOwnerId { get; set; }
    public string Status { get; set; } = string.Empty;

    public static PendingApplicationsQueue Create(IEvent<ApplicationSubmitted> e) => new()
    {
        Id = new ApplicationId(e.StreamId),
        ApplicationId = new ApplicationId(e.StreamId),
        DogListingId = e.Data.DogListingId,
        ApplicantOwnerId = e.Data.ApplicantOwnerId,
        Status = nameof(ApplicationState.Pending)
    };

    public void Apply(ApplicationReviewed e) => Status = nameof(ApplicationState.UnderReview);

    public void Apply(AdditionalDetailsRequested e) => Status = nameof(ApplicationState.ReturnedForAlteration);

    public void Apply(AdditionalDetailsSubmitted e) => Status = nameof(ApplicationState.UnderReview);

    public void Apply(ApplicationMarkedStale e) => Status = nameof(ApplicationState.Stale);

    public void Apply(ApplicationClosed e) => Status = nameof(ApplicationState.Closed);

    public void Apply(ApplicationRejected e) => Status = nameof(ApplicationState.Rejected);

    public void Apply(ApplicationApproved e) => Status = nameof(ApplicationState.Approved);

    public void Apply(ApplicationWithdrawn e) => Status = nameof(ApplicationState.Withdrawn);
}

public static class GetPendingApplicationsQueueEndpoint
{
    [WolverineGet("/api/pending-applications-queue/{id}")]
    public static PendingApplicationsQueue Get([Entity(Required = true)] PendingApplicationsQueue row) => row;

    /// <summary>The queue as staff see it: every application still waiting on the shelter's decision.</summary>
    [WolverineGet("/api/pending-applications-queue")]
    public static Task<IReadOnlyList<PendingApplicationsQueue>> GetAll(IQuerySession session, CancellationToken token)
        => session.Query<PendingApplicationsQueue>()
            .Where(x => x.Status == nameof(ApplicationState.Pending) || x.Status == nameof(ApplicationState.UnderReview))
            .ToListAsync(token);
}
