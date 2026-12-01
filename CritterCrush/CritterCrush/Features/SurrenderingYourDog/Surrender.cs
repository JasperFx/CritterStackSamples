// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Wolverine.Http;
using Wolverine.Persistence;
using CritterCrush.SurrenderingYourDogFullIntake;

namespace CritterCrush.SurrenderingYourDog;

public enum SurrenderStatus
{
    Requested,
    Reviewed,
    AdditionalDetailsRequested,
    AdditionalDetailsSubmitted,
    Accepted,
    Declined
}

/// <summary>
/// the stream started by RequestDogSurrender.
/// the aggregate behind ReviewSurrenderRequest, RequestAdditionalSurrenderDetails, SubmitAdditionalSurrenderDetails, AcceptDogSurrender, DeclineDogSurrender.
/// </summary>
public class Surrender
{
    public SurrenderId Id { get; set; }
    public Guid OwnerId { get; set; }
    public string DogName { get; set; } = string.Empty;
    public Guid? ShelterId { get; set; }
    public SurrenderStatus Status { get; set; }

    /// <summary>The two terminal decisions. The guards that say "already been decided" mean this.</summary>
    public bool IsDecided => Status is SurrenderStatus.Accepted or SurrenderStatus.Declined;

    /// <summary>Reviewed, and not waiting on the member: the states an admin can decide from.</summary>
    public bool IsReadyForDecision => Status is SurrenderStatus.Reviewed or SurrenderStatus.AdditionalDetailsSubmitted;

    public void Apply(DogSurrenderRequested e)
    {
        OwnerId = e.OwnerId;
        DogName = e.DogName;
        Status = SurrenderStatus.Requested;
    }

    public void Apply(SurrenderRequestReviewed e)
    {
        OwnerId = e.OwnerId;
        ShelterId = e.ShelterId;
        Status = SurrenderStatus.Reviewed;
    }

    public void Apply(AdditionalSurrenderDetailsRequested e) => Status = SurrenderStatus.AdditionalDetailsRequested;

    public void Apply(AdditionalSurrenderDetailsSubmitted e) => Status = SurrenderStatus.AdditionalDetailsSubmitted;

    public void Apply(DogSurrenderAccepted e) => Status = SurrenderStatus.Accepted;

    public void Apply(DogSurrenderDeclined e) => Status = SurrenderStatus.Declined;

    public void Apply(AddedToWaitingList e)
    {
        // TODO: fold AddedToWaitingList into the aggregate
    }

    public void Apply(SurrenderPaperworkCompleted e)
    {
        // TODO: fold SurrenderPaperworkCompleted into the aggregate
    }

    public void Apply(OwnershipTransferred e)
    {
        // TODO: fold OwnershipTransferred into the aggregate
    }

    public void Apply(OutcomeReviewFlagged e)
    {
        // TODO: fold OutcomeReviewFlagged into the aggregate
    }

    public void Apply(SurrenderFeePaid e)
    {
        // TODO: fold SurrenderFeePaid into the aggregate
    }

    public void Apply(BehaviorTestCompleted e)
    {
        // TODO: fold BehaviorTestCompleted into the aggregate
    }

    public void Apply(HealthCheckCompleted e)
    {
        // TODO: fold HealthCheckCompleted into the aggregate
    }

    public void Apply(EuthanasiaRecorded e)
    {
        // TODO: fold EuthanasiaRecorded into the aggregate
    }

    public void Apply(IntakeAppointmentScheduled e)
    {
        // TODO: fold IntakeAppointmentScheduled into the aggregate
    }
}

public static class GetSurrenderEndpoint
{
    [WolverineGet("/api/surrenders/{id}")]
    public static Surrender Get([Entity(Required = true)] Surrender surrender) => surrender;
}
