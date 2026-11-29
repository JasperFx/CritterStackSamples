// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;

namespace CritterCrush.VolunteeringAndHomeChecks;

public enum VolunteerApplicationStatus
{
    Submitted,
    Reviewed,
    Approved,
    Rejected
}

/// <summary>
/// the stream started by ApplyToVolunteer.
/// the aggregate behind ReviewVolunteerApplication, ApproveVolunteer, RejectVolunteerApplication, AcceptHomeCheckAssignment.
/// </summary>
public class VolunteerApplication
{
    public VolunteerApplicationId Id { get; set; }
    public Guid ApplicantOwnerId { get; set; }
    public string AreasOfInterest { get; set; } = string.Empty;
    public VolunteerApplicationStatus Status { get; set; }

    /// <summary>The two terminal states. Both guards that say "already been decided" mean this.</summary>
    public bool IsDecided => Status is VolunteerApplicationStatus.Approved or VolunteerApplicationStatus.Rejected;

    public void Apply(VolunteerApplicationSubmitted e)
    {
        ApplicantOwnerId = e.ApplicantOwnerId;
        AreasOfInterest = e.AreasOfInterest;
        Status = VolunteerApplicationStatus.Submitted;
    }

    public void Apply(VolunteerApproved e) => Status = VolunteerApplicationStatus.Approved;

    public void Apply(VolunteerApplicationRejected e) => Status = VolunteerApplicationStatus.Rejected;

    public void Apply(VolunteerApplicationReviewed e) => Status = VolunteerApplicationStatus.Reviewed;
}
