// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.BookingAppointments;

namespace CritterCrush.SurrenderingYourDog;

/// <summary>
/// the stream started by RequestDogSurrender.
/// the aggregate behind ReviewSurrenderRequest, RequestAdditionalSurrenderDetails, SubmitAdditionalSurrenderDetails, AcceptDogSurrender, DeclineDogSurrender.
/// </summary>
public class Surrender
{
    public SurrenderId Id { get; set; }

    public void Apply(DogSurrenderRequested e)
    {
        // TODO: fold DogSurrenderRequested into the aggregate
    }

    public void Apply(DogSurrenderAccepted e)
    {
        // TODO: fold DogSurrenderAccepted into the aggregate
    }

    public void Apply(DogSurrenderDeclined e)
    {
        // TODO: fold DogSurrenderDeclined into the aggregate
    }

    public void Apply(AdditionalSurrenderDetailsRequested e)
    {
        // TODO: fold AdditionalSurrenderDetailsRequested into the aggregate
    }

    public void Apply(SurrenderRequestReviewed e)
    {
        // TODO: fold SurrenderRequestReviewed into the aggregate
    }

    public void Apply(AdditionalSurrenderDetailsSubmitted e)
    {
        // TODO: fold AdditionalSurrenderDetailsSubmitted into the aggregate
    }
}
