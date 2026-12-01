// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.CheckingApplicationStatus;
using CritterCrush.ShelterReviewsApplication;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>A stream the generated specifications arrange events on.</summary>
public class Application
{
    public Guid Id { get; set; }

    public void Apply(ApplicationSubmitted e)
    {
        // TODO: fold ApplicationSubmitted into the aggregate
    }

    public void Apply(ApplicationLimitReached e)
    {
        // TODO: fold ApplicationLimitReached into the aggregate
    }

    public void Apply(ApplicationApproved e)
    {
        // TODO: fold ApplicationApproved into the aggregate
    }

    public void Apply(ApplicationClosed e)
    {
        // TODO: fold ApplicationClosed into the aggregate
    }

    public void Apply(ApplicationMarkedStale e)
    {
        // TODO: fold ApplicationMarkedStale into the aggregate
    }

    public void Apply(ApplicationRejected e)
    {
        // TODO: fold ApplicationRejected into the aggregate
    }

    public void Apply(AdditionalDetailsRequested e)
    {
        // TODO: fold AdditionalDetailsRequested into the aggregate
    }

    public void Apply(DuplicateSubmissionIgnored e)
    {
        // TODO: fold DuplicateSubmissionIgnored into the aggregate
    }

    public void Apply(ApplicationReviewed e)
    {
        // TODO: fold ApplicationReviewed into the aggregate
    }

    public void Apply(AdditionalDetailsSubmitted e)
    {
        // TODO: fold AdditionalDetailsSubmitted into the aggregate
    }

    public void Apply(ApplicationWithdrawn e)
    {
        // TODO: fold ApplicationWithdrawn into the aggregate
    }

    public void Apply(WithdrawalBlockedAlreadyApproved e)
    {
        // TODO: fold WithdrawalBlockedAlreadyApproved into the aggregate
    }
}
