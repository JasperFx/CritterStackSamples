// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the stream started by ApplyToVolunteer.
/// the aggregate behind ReviewVolunteerApplication, ApproveVolunteer, RejectVolunteerApplication, AcceptHomeCheckAssignment.
/// </summary>
public class VolunteerApplication
{
    public VolunteerApplicationId Id { get; set; }

    public void Apply(VolunteerApplicationSubmitted e)
    {
        // TODO: fold VolunteerApplicationSubmitted into the aggregate
    }

    public void Apply(VolunteerApproved e)
    {
        // TODO: fold VolunteerApproved into the aggregate
    }

    public void Apply(VolunteerApplicationRejected e)
    {
        // TODO: fold VolunteerApplicationRejected into the aggregate
    }

    public void Apply(VolunteerApplicationReviewed e)
    {
        // TODO: fold VolunteerApplicationReviewed into the aggregate
    }
}
