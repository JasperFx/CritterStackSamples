using Grpc.Core;
using ProgressTrackerWithGrpc.Messages;
using ProtoBuf.Grpc.Client;

namespace ProgressTrackerWithGrpc.Tests;

[Collection(nameof(AppCollection))]
public class ProgressTests(AppFixture fixture)
{
    private readonly IProgressTrackerService _tracker = fixture.Channel.CreateGrpcService<IProgressTrackerService>();

    [Fact]
    public async Task a_full_job_reports_every_step()
    {
        var progress = new List<JobProgress>();
        await foreach (var p in _tracker.RunJob(new RunJobRequest { JobName = "build", Steps = 4, StepDelayMs = 10 }))
        {
            progress.Add(p);
        }

        progress.Select(x => x.Step).ShouldBe([1, 2, 3, 4]);
        progress.Select(x => x.PercentComplete).ShouldBe([25, 50, 75, 100]);
        progress.ShouldAllBe(x => x.TotalSteps == 4);
        progress.Last().Message.ShouldBe("[build] Completed step 4/4");
    }

    [Fact]
    public async Task the_client_cancels_mid_stream()
    {
        using var cts = new CancellationTokenSource();
        var steps = new List<int>();

        var ex = await Should.ThrowAsync<RpcException>(async () =>
        {
            await foreach (var p in _tracker.RunJob(
                               new RunJobRequest { JobName = "deploy", Steps = 10, StepDelayMs = 50 }, cts.Token))
            {
                steps.Add(p.Step);
                if (p.Step == 3) await cts.CancelAsync();
            }
        });

        ex.StatusCode.ShouldBe(StatusCode.Cancelled);
        steps.ShouldBe([1, 2, 3]);
    }
}
