// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The read model is the generator's; its members, the folds and the query are the implementation.
// Nothing regenerates this file.

using System;
using CritterCrush.ShelterReviewsApplication;
using CritterCrush.TheWouldBeAdopter;
using JasperFx.Events;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.CheckingApplicationStatus;

/// <summary>
/// the read model of ApplicationStatus: where the applicant's application stands, one row per application, folded
/// from the application's own stream. A submission refused at the limit shows Closed: it never opened.
/// </summary>
public class ApplicationStatus
{
    public ApplicationId Id { get; set; }
    public Guid ApplicantOwnerId { get; set; }
    public DogListingId DogListingId { get; set; }
    public string Status { get; set; } = string.Empty;

    public static ApplicationStatus Create(IEvent<ApplicationSubmitted> e) => new()
    {
        Id = new ApplicationId(e.StreamId),
        ApplicantOwnerId = e.Data.ApplicantOwnerId,
        DogListingId = e.Data.DogListingId,
        Status = nameof(ApplicationState.Pending)
    };

    public static ApplicationStatus Create(IEvent<ApplicationLimitReached> e) => new()
    {
        Id = new ApplicationId(e.StreamId),
        ApplicantOwnerId = e.Data.ApplicantOwnerId,
        DogListingId = e.Data.DogListingId,
        Status = nameof(ApplicationState.Closed)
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

public static class GetApplicationStatusEndpoint
{
    [WolverineGet("/api/applications/{id}/status")]
    public static ApplicationStatus Get([Entity(Required = true)] ApplicationStatus status) => status;
}
