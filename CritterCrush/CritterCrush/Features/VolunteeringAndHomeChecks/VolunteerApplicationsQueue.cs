// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the read model of VolunteerApplicationsQueue.
/// </summary>
public record VolunteerApplicationsQueue(VolunteerApplicationId Id, VolunteerApplicationId VolunteerApplicationId, Guid ApplicantOwnerId, string AreasOfInterest, string Status)
{
    public static VolunteerApplicationsQueue Create(VolunteerApplicationSubmitted e)
    {
        // TODO: build the view from VolunteerApplicationSubmitted, the first event it sees
        throw new NotImplementedException("TODO: VolunteerApplicationsQueue from VolunteerApplicationSubmitted");
    }
}
