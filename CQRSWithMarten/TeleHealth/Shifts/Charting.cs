using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Http.Marten;
using Wolverine.Marten;

namespace TeleHealth.Shifts;

public record StartCharting(int Version);

public record CompleteCharting(
    // This version is meant to mean "I was issued
    // assuming that the ProviderShift is currently
    // at this version in the server, and if the version
    // has shifted since, then this command is now invalid"
    int Version
);

public record ChartingResponse(ProviderStatus Status);

public static class StartChartingEndpoint
{
    public static ProblemDetails Validate(ProviderShift shift)
        => shift.Status == ProviderStatus.Ready
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "Only a ready provider can start charting", Status = 400 };

    [EmptyResponse]
    [WolverinePost("/shifts/{providerShiftId:guid}/charting/start")]
    public static ChartingStarted Post(StartCharting command, [Aggregate("providerShiftId")] ProviderShift shift)
        => new();
}

public static class CompleteChartingEndpoint
{
    // Validate() runs first, and a ProblemDetails with problems stops the request with a 400
    public static ProblemDetails Validate(ProviderShift shift)
        => shift.Status == ProviderStatus.Charting
            ? WolverineContinue.NoProblems
            : new ProblemDetails { Detail = "The shift is not currently charting", Status = 400 };

    [WolverinePost("/shifts/{providerShiftId:guid}/charting/complete")]
    public static (ChartingResponse, Events) Post(
        CompleteCharting command,
        [Aggregate("providerShiftId")] ProviderShift shift)
    {
        return (
            // The HTTP response body. Not the event: forwarded events
            // and response bodies are best kept apart
            new ChartingResponse(ProviderStatus.Paused),

            // An event to be appended to the ProviderShift stream. Because of
            // UseFastEventForwarding, it's also published to Wolverine when
            // the transaction commits
            [new ChartingFinished(shift.Id)]
        );
    }
}

// This is where the forwarded ChartingFinished event goes, on the durable "charting"
// local queue configured in Program.cs. The routing rule there is for ChartingFinished, so
// the handler takes ChartingFinished. Wolverine also lets a handler take IEvent<ChartingFinished>
// for Marten's metadata, but that is a different message type with routing of its own
public static class ChartingFinishedHandler
{
    // Nothing about the shift needs deciding here, so there's no aggregate to load: the handler
    // returns a plain append of ProviderReady to the stream named by
    // ChartingFinished.ProviderShiftId, and Wolverine's transaction commits it
    public static IMartenOp Handle(ChartingFinished e)
        // Once the paperwork is done, the provider is ready for the next patient
        => MartenOps.Append(e.ProviderShiftId, new ProviderReady());
}
