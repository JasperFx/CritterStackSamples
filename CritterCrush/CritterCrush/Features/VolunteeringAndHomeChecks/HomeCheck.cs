// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Wolverine.Http;
using Wolverine.Persistence;

namespace CritterCrush.VolunteeringAndHomeChecks;

public enum HomeCheckStatus
{
    Requested,
    Accepted,
    Reported
}

/// <summary>
/// the stream started by RequestHomeCheck.
/// the aggregate behind AcceptHomeCheckAssignment, SubmitHomeCheckReport.
/// </summary>
public class HomeCheck
{
    public HomeCheckId Id { get; set; }
    public Guid ApplicationId { get; set; }
    public Guid OwnerId { get; set; }
    public Guid ShelterId { get; set; }
    public VolunteerApplicationId? VolunteerApplicationId { get; set; }
    public Guid? AssignmentId { get; set; }
    public HomeCheckStatus Status { get; set; }

    public void Apply(HomeCheckRequested e)
    {
        ApplicationId = e.ApplicationId;
        OwnerId = e.OwnerId;
        ShelterId = e.ShelterId;
        Status = HomeCheckStatus.Requested;
    }

    public void Apply(HomeCheckAssignmentAccepted e)
    {
        VolunteerApplicationId = e.VolunteerApplicationId;
        AssignmentId = e.AssignmentId;
        Status = HomeCheckStatus.Accepted;
    }

    public void Apply(HomeCheckReportSubmitted e) => Status = HomeCheckStatus.Reported;
}

public static class GetHomeCheckEndpoint
{
    [WolverineGet("/api/home-checks/{id}")]
    public static HomeCheck Get([Entity(Required = true)] HomeCheck homeCheck) => homeCheck;
}
