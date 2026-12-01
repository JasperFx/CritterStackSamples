// Imported from an event model by `bobcat import-event-model`.
//
// A stub has only the fields the model names, typed from what it declares or from its
// example values, plus an Id where the model names no identity. Add the rest as the
// behaviour takes shape. Nothing regenerates this file, so your edits are safe.

using System;
using CritterCrush.TheWouldBeAdopter;
using Wolverine;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.ShelterReviewsApplication;

/// <summary>
/// the command of CloseStaleApplication.
/// </summary>
public record CloseStaleApplication(ApplicationId Id);

/// <summary>
/// emitted by CloseStaleApplication.
/// </summary>
public record ApplicationClosed;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'CloseStaleApplication'.
// It is yours now: the scaffold never writes to this class again.
public static class CloseStaleApplicationHandler
{
    public static ApplicationClosed? Handle(CloseStaleApplication command, [WriteModel] Application application)
    {
        // Fill this in and delete the throw -- the shape is:
        //     return new ApplicationClosed(...);   // or null when there is nothing to record
        // If the stream may not exist yet, make the parameter Application?
        // -- [WriteModel] then does not require it
        throw new NotImplementedException("TODO: CloseStaleApplication");
    }
}
