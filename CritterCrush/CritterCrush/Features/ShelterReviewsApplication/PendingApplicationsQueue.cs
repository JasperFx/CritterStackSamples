// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.CheckingApplicationStatus;
using CritterCrush.TheWouldBeAdopter;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the read model of PendingApplicationsQueue.
/// </summary>
public record PendingApplicationsQueue(Guid Id, ApplicationId ApplicationId, Guid DogListingId, Guid ApplicantOwnerId, string Status)
{
    public static PendingApplicationsQueue Create(ApplicationSubmitted e)
    {
        // TODO: build the view from ApplicationSubmitted, the first event it sees
        throw new NotImplementedException("TODO: PendingApplicationsQueue from ApplicationSubmitted");
    }

    public PendingApplicationsQueue Apply(ApplicationReviewed e)
    {
        // TODO: fold ApplicationReviewed into the view, as a copy: this with { ... }
        return this;
    }

    public PendingApplicationsQueue Apply(AdditionalDetailsRequested e)
    {
        // TODO: fold AdditionalDetailsRequested into the view, as a copy: this with { ... }
        return this;
    }

    public PendingApplicationsQueue Apply(AdditionalDetailsSubmitted e)
    {
        // TODO: fold AdditionalDetailsSubmitted into the view, as a copy: this with { ... }
        return this;
    }

    public PendingApplicationsQueue Apply(ApplicationMarkedStale e)
    {
        // TODO: fold ApplicationMarkedStale into the view, as a copy: this with { ... }
        return this;
    }

    public PendingApplicationsQueue Apply(ApplicationClosed e)
    {
        // TODO: fold ApplicationClosed into the view, as a copy: this with { ... }
        return this;
    }

    public PendingApplicationsQueue Apply(ApplicationRejected e)
    {
        // TODO: fold ApplicationRejected into the view, as a copy: this with { ... }
        return this;
    }

    public PendingApplicationsQueue Apply(ApplicationApproved e)
    {
        // TODO: fold ApplicationApproved into the view, as a copy: this with { ... }
        return this;
    }

    public PendingApplicationsQueue Apply(ApplicationWithdrawn e)
    {
        // TODO: fold ApplicationWithdrawn into the view, as a copy: this with { ... }
        return this;
    }
}
