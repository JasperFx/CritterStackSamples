// Imported from an event model by `bobcat import-event-model`, then filled in by hand.
//
// The records and the handler skeleton are the generator's; the fields, the guards and the bodies
// are the implementation. Nothing regenerates this file.

using System;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace CritterCrush.TheWouldBeAdopter;

/// <summary>
/// the command of ResubmitSameApplication: the applicant sends an application they have already sent.
/// </summary>
public record ResubmitSameApplication(ApplicationId Id);

/// <summary>
/// emitted by ResubmitSameApplication: the resubmission changes nothing, and the board records that it happened.
/// </summary>
public record DuplicateSubmissionIgnored(bool WasDuplicate);

/// <summary>Idempotent: the application stays as it is, whatever its status; a missing one is Wolverine's 404.</summary>
public static class ResubmitSameApplicationEndpoint
{
    [WolverinePost("/api/resubmit-same-application")]
    [EmptyResponse]
    public static DuplicateSubmissionIgnored Post(ResubmitSameApplication command, [WriteModel] Application application)
        => new(true);
}
