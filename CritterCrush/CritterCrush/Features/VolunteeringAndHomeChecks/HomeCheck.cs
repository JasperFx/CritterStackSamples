// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the stream started by RequestHomeCheck.
/// the aggregate behind AcceptHomeCheckAssignment, SubmitHomeCheckReport.
/// </summary>
public class HomeCheck
{
    public HomeCheckId Id { get; set; }

    public void Apply(HomeCheckRequested e)
    {
        // TODO: fold HomeCheckRequested into the aggregate
    }

    public void Apply(HomeCheckAssignmentAccepted e)
    {
        // TODO: fold HomeCheckAssignmentAccepted into the aggregate
    }

    public void Apply(HomeCheckReportSubmitted e)
    {
        // TODO: fold HomeCheckReportSubmitted into the aggregate
    }
}
