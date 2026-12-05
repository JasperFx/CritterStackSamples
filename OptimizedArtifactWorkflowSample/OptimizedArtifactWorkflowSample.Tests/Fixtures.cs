using Alba;
using JasperFx.CommandLine;
using Marten;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace OptimizedArtifactWorkflowSample.Tests;

public static class SampleHost
{
    public static async Task<IAlbaHost> Start(string environment)
    {
        JasperFxEnvironment.AutoStartHost = true;

        return await AlbaHost.For<Program>(x =>
        {
            x.UseEnvironment(environment);
            x.ConfigureServices(services =>
            {
                // Under the test runner the entry assembly is this test project. Say where the handlers
                // are, and so where the pre-generated code is
                services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);
            });
        });
    }
}

/// <summary>The application in Development: code generated at runtime, the schema built at startup</summary>
public class DevelopmentFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        Host = await SampleHost.Start("Development");
        await Host.CleanAllMartenDataAsync();
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

/// <summary>The application in Production: pre-generated code only, and hands off the database</summary>
public class ProductionFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        // Production doesn't touch the database schema, so deploy it first, as `dotnet run -- resources setup`
        // would: a Development host builds Marten's and Wolverine's tables as it starts
        await using (var deployment = await SampleHost.Start("Development"))
        {
            await deployment.CleanAllMartenDataAsync();
        }

        Host = await SampleHost.Start("Production");
    }

    public async ValueTask DisposeAsync() => await Host.DisposeAsync();
}

[CollectionDefinition(nameof(DevelopmentCollection))]
public class DevelopmentCollection : ICollectionFixture<DevelopmentFixture>;

[CollectionDefinition(nameof(ProductionCollection))]
public class ProductionCollection : ICollectionFixture<ProductionFixture>;
