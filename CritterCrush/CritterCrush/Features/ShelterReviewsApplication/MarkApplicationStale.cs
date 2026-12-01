// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheWouldBeAdopter;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of MarkApplicationStale: scheduled by RequestAdditionalDetails, due StaleAfterDays later.
/// </summary>
public record MarkApplicationStale(ApplicationId Id);

/// <summary>
/// emitted by MarkApplicationStale. ClosesAfterDays is when a stale application is closed.
/// </summary>
public record ApplicationMarkedStale(int ClosesAfterDays);

/// <summary>
/// Time-based automation: when the request for details comes due unanswered, the application goes stale and the
/// closing clock starts, CloseStaleApplication delayed by ClosesAfterDays. When the applicant has answered, or the
/// application moved on any other way, it does nothing. A missing application is dropped.
/// </summary>
public static class MarkApplicationStaleHandler
{
    /// <summary>The board's closesAfterDays.</summary>
    public const int ClosesAfterDays = 30;

    public static (EventsToAppend, OutgoingMessages) Handle(MarkApplicationStale command, [WriteModel] Application application)
    {
        if (application.Status != ApplicationState.ReturnedForAlteration)
        {
            return (new EventsToAppend(), new OutgoingMessages());
        }

        return (
            new EventsToAppend { new ApplicationMarkedStale(ClosesAfterDays) },
            new OutgoingMessages { new CloseStaleApplication(command.Id).DelayedFor(TimeSpan.FromDays(ClosesAfterDays)) });
    }
}
