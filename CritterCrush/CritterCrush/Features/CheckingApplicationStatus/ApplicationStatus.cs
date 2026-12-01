// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.ShelterReviewsApplication;
using CritterCrush.TheWouldBeAdopter;

namespace CritterCrush.CheckingApplicationStatus;

/// <summary>
/// the read model of ApplicationStatus.
/// </summary>
public record ApplicationStatus(Guid Id, string Status)
{
    public static ApplicationStatus Create(ApplicationSubmitted e)
    {
        // TODO: build the view from ApplicationSubmitted, the first event it sees
        throw new NotImplementedException("TODO: ApplicationStatus from ApplicationSubmitted");
    }

    public static ApplicationStatus Create(ApplicationLimitReached e)
    {
        // TODO: build the view from ApplicationLimitReached, the first event it sees
        throw new NotImplementedException("TODO: ApplicationStatus from ApplicationLimitReached");
    }

    public ApplicationStatus Apply(ApplicationReviewed e)
    {
        // TODO: fold ApplicationReviewed into the view, as a copy: this with { ... }
        return this;
    }

    public ApplicationStatus Apply(AdditionalDetailsRequested e)
    {
        // TODO: fold AdditionalDetailsRequested into the view, as a copy: this with { ... }
        return this;
    }

    public ApplicationStatus Apply(AdditionalDetailsSubmitted e)
    {
        // TODO: fold AdditionalDetailsSubmitted into the view, as a copy: this with { ... }
        return this;
    }

    public ApplicationStatus Apply(ApplicationMarkedStale e)
    {
        // TODO: fold ApplicationMarkedStale into the view, as a copy: this with { ... }
        return this;
    }

    public ApplicationStatus Apply(ApplicationClosed e)
    {
        // TODO: fold ApplicationClosed into the view, as a copy: this with { ... }
        return this;
    }

    public ApplicationStatus Apply(ApplicationRejected e)
    {
        // TODO: fold ApplicationRejected into the view, as a copy: this with { ... }
        return this;
    }

    public ApplicationStatus Apply(ApplicationApproved e)
    {
        // TODO: fold ApplicationApproved into the view, as a copy: this with { ... }
        return this;
    }

    public ApplicationStatus Apply(ApplicationWithdrawn e)
    {
        // TODO: fold ApplicationWithdrawn into the view, as a copy: this with { ... }
        return this;
    }
}
