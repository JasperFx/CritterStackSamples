// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using JasperFx.Events;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.VolunteeringAndHomeChecks;

/// <summary>
/// the command of AcceptHomeCheckAssignment: a volunteer takes a requested home check and proposes a time.
/// </summary>
public record AcceptHomeCheckAssignment(HomeCheckId HomeCheckId, VolunteerApplicationId VolunteerApplicationId, DateTimeOffset ProposedFor);

/// <summary>
/// emitted by AcceptHomeCheckAssignment: a volunteer took the assignment and proposed a time to visit.
/// AssignmentId is minted here and becomes the appointment's stream in BookingAppointments.
/// </summary>
public record HomeCheckAssignmentAccepted(Guid AssignmentId, Guid OwnerId, Guid ShelterId, VolunteerApplicationId VolunteerApplicationId, DateTimeOffset ProposedFor);

/// <summary>
/// A decision over two streams: the home check being taken and the volunteer taking it. Only the home
/// check's stream gains an event; the volunteer's application is read for its approval and left alone.
/// </summary>
public static class AcceptHomeCheckAssignmentEndpoint
{
    public static ProblemDetails Validate(
        IEventStream<HomeCheck> homeCheckStream,
        IEventStream<VolunteerApplication> volunteerApplicationStream)
    {
        if (homeCheckStream.Aggregate is not { } homeCheck)
            return new ProblemDetails { Detail = "No such home check", Status = 404 };

        if (volunteerApplicationStream.Aggregate is not { } volunteer)
            return new ProblemDetails { Detail = "No such volunteer application", Status = 404 };

        if (homeCheck.Status != HomeCheckStatus.Requested)
            return new ProblemDetails { Detail = "This home check is already assigned", Status = 400 };

        if (volunteer.Status != VolunteerApplicationStatus.Approved)
            return new ProblemDetails { Detail = "This volunteer has not been approved", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/accept-home-check-assignment")]
    public static void Post(
        AcceptHomeCheckAssignment command,
        [WriteModel(nameof(AcceptHomeCheckAssignment.HomeCheckId))]
        IEventStream<HomeCheck> homeCheckStream,
        [WriteModel(nameof(AcceptHomeCheckAssignment.VolunteerApplicationId))]
        IEventStream<VolunteerApplication> volunteerApplicationStream)
    {
        var homeCheck = homeCheckStream.Aggregate!;

        // The assignment gets its OWN identity. It cannot be the home check's id: Marten's stream id space is
        // global across aggregate types, so the Appointment downstream would be claiming an id the HomeCheck
        // already owns. Minting it here, not in the automation, is what keeps the appointment's stream
        // predictable: an id the automation invents is an id no specification can assert on.
        homeCheckStream.AppendOne(new HomeCheckAssignmentAccepted(
            Guid.CreateVersion7(), homeCheck.OwnerId, homeCheck.ShelterId, command.VolunteerApplicationId, command.ProposedFor));
    }
}
