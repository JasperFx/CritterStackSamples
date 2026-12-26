using Alba;
using Microsoft.Extensions.DependencyInjection;

namespace BddToolsToBobcat.Specs.Reqnroll;

/// <summary>One host for the class, started before the first specification and stopped after the last.</summary>
public class QuestionBoardHost : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
        => Host = await AlbaHost.For<Program>(x => x.ConfigureServices(services => services.ShareClock()));

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}
