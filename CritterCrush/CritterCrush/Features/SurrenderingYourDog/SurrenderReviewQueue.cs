// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.BookingAppointments;

namespace CritterCrush.SurrenderingYourDog;

/// <summary>
/// the read model of SurrenderReviewQueue.
/// </summary>
public record SurrenderReviewQueue(SurrenderId Id, SurrenderId SurrenderId, string DogName, Guid OwnerOwnerId, string Status)
{
    public static SurrenderReviewQueue Create(DogSurrenderRequested e)
    {
        // TODO: build the view from DogSurrenderRequested, the first event it sees
        throw new NotImplementedException("TODO: SurrenderReviewQueue from DogSurrenderRequested");
    }

    public SurrenderReviewQueue Apply(SurrenderRequestReviewed e)
    {
        // TODO: fold SurrenderRequestReviewed into the view, as a copy: this with { ... }
        return this;
    }

    public SurrenderReviewQueue Apply(AdditionalSurrenderDetailsRequested e)
    {
        // TODO: fold AdditionalSurrenderDetailsRequested into the view, as a copy: this with { ... }
        return this;
    }

    public SurrenderReviewQueue Apply(AdditionalSurrenderDetailsSubmitted e)
    {
        // TODO: fold AdditionalSurrenderDetailsSubmitted into the view, as a copy: this with { ... }
        return this;
    }

    public SurrenderReviewQueue Apply(DogSurrenderAccepted e)
    {
        // TODO: fold DogSurrenderAccepted into the view, as a copy: this with { ... }
        return this;
    }

    public SurrenderReviewQueue Apply(DogSurrenderDeclined e)
    {
        // TODO: fold DogSurrenderDeclined into the view, as a copy: this with { ... }
        return this;
    }
}
