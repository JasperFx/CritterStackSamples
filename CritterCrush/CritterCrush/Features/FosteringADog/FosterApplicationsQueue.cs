// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.FosteringADog;

/// <summary>
/// the read model of FosterApplicationsQueue.
/// </summary>
public record FosterApplicationsQueue(FosterApplicationId Id, FosterApplicationId FosterApplicationId, Guid ApplicantOwnerId, string Status)
{
    public static FosterApplicationsQueue Create(FosterApplicationSubmitted e)
    {
        // TODO: build the view from FosterApplicationSubmitted, the first event it sees
        throw new NotImplementedException("TODO: FosterApplicationsQueue from FosterApplicationSubmitted");
    }

    public FosterApplicationsQueue Apply(FosterApplicationReviewed e)
    {
        // TODO: fold FosterApplicationReviewed into the view, as a copy: this with { ... }
        return this;
    }

    public FosterApplicationsQueue Apply(FosterCaregiverApproved e)
    {
        // TODO: fold FosterCaregiverApproved into the view, as a copy: this with { ... }
        return this;
    }

    public FosterApplicationsQueue Apply(FosterApplicationRejected e)
    {
        // TODO: fold FosterApplicationRejected into the view, as a copy: this with { ... }
        return this;
    }
}
