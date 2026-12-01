// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.CheckingApplicationStatus;
using CritterCrush.ShelterReviewsApplication;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// Where an adoption application stands. The board's Application Status view lists exactly these.
/// </summary>
public enum ApplicationState
{
    Pending,
    UnderReview,
    ReturnedForAlteration,
    Approved,
    Rejected,
    Withdrawn,
    Stale,
    Closed
}

/// <summary>
/// An adoption application: started by SubmitApplication, reviewed and decided by ShelterReviewsApplication,
/// withdrawn by the applicant in CheckingApplicationStatus. Its own stream, keyed by <see cref="ApplicationId"/>.
/// </summary>
public class Application
{
    public ApplicationId Id { get; set; }
    public Guid ApplicantOwnerId { get; set; }
    public DogListingId DogListingId { get; set; }
    public ApplicationState Status { get; set; }

    /// <summary>
    /// Counts toward the applicant's limit of open applications. Approved, Rejected, Withdrawn and Closed are done.
    /// </summary>
    public bool IsOpen => Status is ApplicationState.Pending or ApplicationState.UnderReview
        or ApplicationState.ReturnedForAlteration or ApplicationState.Stale;

    public void Apply(ApplicationSubmitted e)
    {
        ApplicantOwnerId = e.ApplicantOwnerId;
        DogListingId = e.DogListingId;
        Status = ApplicationState.Pending;
    }

    /// <summary>A submission refused at the limit never opens: its stream records the refusal and nothing else.</summary>
    public void Apply(ApplicationLimitReached e)
    {
        ApplicantOwnerId = e.ApplicantOwnerId;
        DogListingId = e.DogListingId;
        Status = ApplicationState.Closed;
    }

    public void Apply(DuplicateSubmissionIgnored e)
    {
    }

    public void Apply(ApplicationReviewed e) => Status = ApplicationState.UnderReview;

    public void Apply(AdditionalDetailsRequested e) => Status = ApplicationState.ReturnedForAlteration;

    public void Apply(AdditionalDetailsSubmitted e) => Status = ApplicationState.UnderReview;

    public void Apply(ApplicationMarkedStale e) => Status = ApplicationState.Stale;

    public void Apply(ApplicationClosed e) => Status = ApplicationState.Closed;

    public void Apply(ApplicationRejected e) => Status = ApplicationState.Rejected;

    public void Apply(ApplicationApproved e) => Status = ApplicationState.Approved;

    public void Apply(ApplicationWithdrawn e) => Status = ApplicationState.Withdrawn;

    /// <summary>A blocked withdrawal is recorded on the stream and changes nothing.</summary>
    public void Apply(WithdrawalBlockedAlreadyApproved e)
    {
    }
}

public static class GetApplicationEndpoint
{
    [WolverineGet("/api/applications/{id}")]
    public static Application Get([Entity(Required = true)] Application application) => application;
}
