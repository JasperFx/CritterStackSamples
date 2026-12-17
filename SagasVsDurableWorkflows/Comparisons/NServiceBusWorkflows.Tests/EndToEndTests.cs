using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NServiceBusWorkflows.MoneyTransfer;

namespace NServiceBusWorkflows.Tests;

// TestableSaga never runs the endpoint, so this runs one transfer through a real one, hosted the way NServiceBus 10
// recommends, on the learning transport and learning persistence (files under the test's own folder). NServiceBus has
// no equivalent of Wolverine's tracked session, so the test waits for the outcome event with a handler of its own
public class EndToEndTests : IAsyncLifetime
{
    public static readonly TaskCompletionSource<object> Outcome = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly Bank _bank = new();
    private readonly string _storage = Path.Combine(Path.GetTempPath(), "nsb-sagas", Guid.NewGuid().ToString("N"));
    private IHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddSingleton(_bank);
        builder.Services.AddNServiceBusEndpoint(WorkflowEndpoint.Configure("money-transfer", _storage));
        _host = builder.Build();
        await _host.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
        Directory.Delete(_storage, recursive: true);
    }

    [Fact]
    public async Task a_transfer_runs_through_a_real_endpoint()
    {
        _bank.Open("a", 100m);
        _bank.Open("b", 0m);
        var id = Guid.NewGuid();

        await _host.Services.GetRequiredService<IMessageSession>().SendLocal(new TransferMoney(id, "a", "b", 40m));

        var outcome = await Outcome.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        outcome.ShouldBe(new TransferCompleted(id));
        _bank.BalanceOf("b").ShouldBe(40m);
    }
}

public class OutcomeHandler : IHandleMessages<TransferCompleted>, IHandleMessages<TransferFailed>
{
    public Task Handle(TransferCompleted message, IMessageHandlerContext context)
    {
        EndToEndTests.Outcome.TrySetResult(message);
        return Task.CompletedTask;
    }

    public Task Handle(TransferFailed message, IMessageHandlerContext context)
    {
        EndToEndTests.Outcome.TrySetResult(message);
        return Task.CompletedTask;
    }
}
