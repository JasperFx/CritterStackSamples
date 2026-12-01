// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.ResumingADraftApplication;

/// <summary>
/// the read model of DraftApplications.
/// </summary>
public record DraftApplications(Guid Id, int MaxDraftApplications, Guid ApplicationId, string DogName, DateTimeOffset LastEditedAt)
{
    public static DraftApplications Create(DraftApplicationStarted e)
    {
        // TODO: build the view from DraftApplicationStarted, the first event it sees
        throw new NotImplementedException("TODO: DraftApplications from DraftApplicationStarted");
    }

    public DraftApplications Apply(DraftApplicationResumed e)
    {
        // TODO: fold DraftApplicationResumed into the view, as a copy: this with { ... }
        return this;
    }

    public DraftApplications Apply(DraftApplicationClosedDogNoLongerAvailable e)
    {
        // TODO: fold DraftApplicationClosedDogNoLongerAvailable into the view, as a copy: this with { ... }
        return this;
    }

    public DraftApplications Apply(ApplicationDetailsEdited e)
    {
        // TODO: fold ApplicationDetailsEdited into the view, as a copy: this with { ... }
        return this;
    }
}
