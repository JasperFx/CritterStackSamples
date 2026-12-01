// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheWouldBeAdopter;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.CheckingApplicationStatus;

/// <summary>
/// the command of WithdrawApplication: the applicant takes their application back.
/// </summary>
public record WithdrawApplication(ApplicationId Id);

/// <summary>
/// emitted by WithdrawApplication.
/// </summary>
public record ApplicationWithdrawn;

/// <summary>
/// The board's one guard, as it was built: only an approved application cannot be withdrawn. Every other status
/// is let through, Withdrawn itself included. The refusal is recorded on the application, as the board draws it,
/// rather than answered as a 400; a missing application is Wolverine's 404.
/// </summary>
public static class WithdrawApplicationEndpoint
{
    [WolverinePost("/api/withdraw-application")]
    [EmptyResponse]
    public static EventsToAppend Post(WithdrawApplication command, [WriteModel] Application application)
        => application.Status == ApplicationState.Approved
            ? new EventsToAppend { new WithdrawalBlockedAlreadyApproved() }
            : new EventsToAppend { new ApplicationWithdrawn() };
}
