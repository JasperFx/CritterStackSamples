// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.TheWouldBeAdopter;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.CheckingApplicationStatus;

/// <summary>
/// the command of WithdrawApplication.
/// </summary>
public record WithdrawApplication(ApplicationId Id);

/// <summary>
/// emitted by WithdrawApplication.
/// </summary>
public record ApplicationWithdrawn;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'WithdrawApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class WithdrawApplicationEndpoint
{
    public static ProblemDetails Validate(WithdrawApplication command, Application application)
    {
        // TODO: the guards your specifications describe. Return a ProblemDetails to refuse the request.
        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/withdraw-application")]
    [EmptyResponse]
    public static EventsToAppend Post(WithdrawApplication command, [WriteModel] Application application)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new EventsToAppend { new ApplicationWithdrawn(...), new WithdrawalBlockedAlreadyApproved(...) };
        throw new NotImplementedException("TODO: WithdrawApplication");
    }
}
