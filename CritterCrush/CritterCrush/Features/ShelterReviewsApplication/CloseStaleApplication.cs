// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using CritterCrush.TheWouldBeAdopter;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of CloseStaleApplication: scheduled by MarkApplicationStale, due ClosesAfterDays later.
/// </summary>
public record CloseStaleApplication(ApplicationId Id);

/// <summary>
/// emitted by CloseStaleApplication.
/// </summary>
public record ApplicationClosed;

/// <summary>
/// Time-based automation: a still-stale application is closed. One the applicant answered meanwhile (back under
/// review), or that was decided or withdrawn, is left alone.
/// </summary>
public static class CloseStaleApplicationHandler
{
    public static EventsToAppend Handle(CloseStaleApplication command, [WriteModel] Application application)
        => application.Status == ApplicationState.Stale
            ? new EventsToAppend { new ApplicationClosed() }
            : new EventsToAppend();
}
