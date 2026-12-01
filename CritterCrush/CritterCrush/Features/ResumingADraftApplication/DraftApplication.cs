// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;

namespace CritterCrush.ResumingADraftApplication;

/// <summary>
/// the stream started by StartDraftApplication.
/// the aggregate behind ResumeDraftApplication, EditApplicationDetails.
/// </summary>
public class DraftApplication
{
    public DraftApplicationId Id { get; set; }

    public void Apply(DraftApplicationStarted e)
    {
        // TODO: fold DraftApplicationStarted into the aggregate
    }

    public void Apply(ApplicationDetailsEdited e)
    {
        // TODO: fold ApplicationDetailsEdited into the aggregate
    }

    public void Apply(DraftApplicationResumed e)
    {
        // TODO: fold DraftApplicationResumed into the aggregate
    }

    public void Apply(DraftApplicationClosedDogNoLongerAvailable e)
    {
        // TODO: fold DraftApplicationClosedDogNoLongerAvailable into the aggregate
    }
}
