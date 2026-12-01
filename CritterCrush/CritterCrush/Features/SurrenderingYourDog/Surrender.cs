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

    public void Apply(DogSurrenderAccepted e)
    {
        Status = SurrenderStatus.Accepted;
        IntakeMode = e.IntakeMode;
    }

    public void Apply(DogSurrenderDeclined e) => Status = SurrenderStatus.Declined;

    // ---- The in-progress intake, SurrenderingYourDogFullIntake. A FullIntake shelter's acceptance opens it rather
    // ---- than closing the request; the staff steps fold here, on the request's own stream.

    public SurrenderIntakeMode IntakeMode { get; set; }
    public int? WaitlistPosition { get; set; }
    public DateTimeOffset? IntakeAppointmentDate { get; set; }
    public bool PaperworkCompleted { get; set; }
    public bool FeeSettled { get; set; }
    public bool HealthChecked { get; set; }

    /// <summary>Null until a behavior test has been performed; then whether the dog can be rehomed.</summary>
    public bool? SuitableForRehoming { get; set; }

    public bool FlaggedForOutcomeReview { get; set; }
    public DateTimeOffset? OwnershipTransferredAt { get; set; }
    public bool EuthanasiaRecorded { get; set; }

    /// <summary>On the waiting list until its intake appointment is scheduled.</summary>
    public bool IsOnWaitingList => WaitlistPosition is not null && IntakeAppointmentDate is null;

    /// <summary>The intake ends with the dog the shelter's, or with the recorded outcome.</summary>
    public bool IsIntakeFinished => OwnershipTransferredAt is not null || EuthanasiaRecorded;

    /// <summary>Accepted by a FullIntake shelter and not finished: the state the pipeline's staff steps work on.</summary>
    public bool IsIntakeOpen => Status == SurrenderStatus.Accepted && IntakeMode == SurrenderIntakeMode.FullIntake && !IsIntakeFinished;

    public void Apply(AddedToWaitingList e) => WaitlistPosition = e.WaitlistPosition;

    public void Apply(IntakeAppointmentScheduled e) => IntakeAppointmentDate = e.AppointmentDate;

    public void Apply(SurrenderPaperworkCompleted e) => PaperworkCompleted = true;

    public void Apply(SurrenderFeePaid e) => FeeSettled = true;

    public void Apply(HealthCheckCompleted e) => HealthChecked = true;

    public void Apply(BehaviorTestCompleted e) => SuitableForRehoming = e.SuitableForRehoming;

    public void Apply(OwnershipTransferred e) => OwnershipTransferredAt = e.TransferredAt;

    public void Apply(OutcomeReviewFlagged e) => FlaggedForOutcomeReview = true;

    public void Apply(EuthanasiaRecorded e) => EuthanasiaRecorded = true;
}

public static class GetSurrenderEndpoint
{
    [WolverineGet("/api/surrenders/{id}")]
    public static Surrender Get([Entity(Required = true)] Surrender surrender) => surrender;
}
