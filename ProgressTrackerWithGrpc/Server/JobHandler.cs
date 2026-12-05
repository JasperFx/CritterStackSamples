using System.Runtime.CompilerServices;
using ProgressTrackerWithGrpc.Messages;

namespace ProgressTrackerWithGrpc.Server;

/// <summary>
///     Simulates a multi-step job and streams back one <see cref="JobProgress" /> per completed step. The
///     generated gRPC service forwards to it with <c>IMessageBus.StreamAsync&lt;T&gt;</c> and passes the
///     caller's cancellation token, so a client that cancels mid-stream stops the work here too: the token
///     reaches the <c>Task.Delay</c> standing in for the real work.
/// </summary>
public static class JobHandler
{
    public static async IAsyncEnumerable<JobProgress> Handle(
        RunJobRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var step = 1; step <= request.Steps; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(request.StepDelayMs, cancellationToken);

            yield return new JobProgress
            {
                Step = step,
                TotalSteps = request.Steps,
                PercentComplete = (int)(step * 100.0 / request.Steps),
                Message = $"[{request.JobName}] Completed step {step}/{request.Steps}"
            };
        }
    }
}
