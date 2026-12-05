using Alba;
using JasperFx;
using JasperFx.CodeGeneration;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Runtime;
using Wolverine.Tracking;

namespace OptimizedArtifactWorkflowSample.Tests;

public static class Checks
{
    public static Type HandlerTypeFor<T>(this IAlbaHost host)
        => host.GetRuntime().Handlers.HandlerFor<T>()!.GetType();

    // POST a number, wait for the TrackedMessage to be handled, then read it back over HTTP
    public static async Task RoundTrip(this IAlbaHost host)
    {
        var number = Random.Shared.Next(1, 1_000_000);

        await host.TrackActivity().Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => host.Scenario(x =>
            {
                x.Post.Url($"/messages/{number}");
                x.StatusCodeShouldBe(202);
            })));

        var received = await host.GetAsJson<ReceivedMessage[]>("/messages");
        received!.ShouldContain(x => x.Number == number);
    }
}

[Collection(nameof(DevelopmentCollection))]
public class in_development(DevelopmentFixture fixture)
{
    [Fact]
    public void code_is_generated_at_runtime()
    {
        fixture.Host.GetRuntime().Options.CodeGeneration.TypeLoadMode.ShouldBe(TypeLoadMode.Dynamic);

        // Compiled by Roslyn into an assembly of its own, loaded from memory. The pre-generated copy of
        // the same type in the application assembly is ignored
        var handlerType = fixture.Host.HandlerTypeFor<TrackedMessage>();
        handlerType.Assembly.ShouldNotBe(typeof(Program).Assembly);
        handlerType.Assembly.Location.ShouldBeEmpty();
    }

    [Fact]
    public void the_schema_is_built_as_the_application_starts()
    {
        ((DocumentStore)fixture.Host.DocumentStore()).Options.AutoCreateSchemaObjects.ShouldBe(AutoCreate.CreateOrUpdate);
    }

    [Fact]
    public Task messages_and_endpoints_work() => fixture.Host.RoundTrip();
}

[Collection(nameof(ProductionCollection))]
public class in_production(ProductionFixture fixture)
{
    [Fact]
    public void code_is_loaded_from_the_application_assembly()
    {
        fixture.Host.GetRuntime().Options.CodeGeneration.TypeLoadMode.ShouldBe(TypeLoadMode.Static);

        // The type `dotnet run -- codegen write` put in Internal/Generated, compiled into the application
        var handlerType = fixture.Host.HandlerTypeFor<TrackedMessage>();
        handlerType.Assembly.ShouldBe(typeof(Program).Assembly);
        handlerType.Namespace.ShouldBe("Internal.Generated.WolverineHandlers");
    }

    [Fact]
    public void the_database_is_left_alone()
    {
        ((DocumentStore)fixture.Host.DocumentStore()).Options.AutoCreateSchemaObjects.ShouldBe(AutoCreate.None);
    }

    [Fact]
    public void a_missing_pre_generated_type_would_stop_the_application()
    {
        // The host above started, so every handler and endpoint it needs was found pre-generated
        fixture.Host.Services.GetRequiredService<JasperFxOptions>().Production.AssertAllPreGeneratedTypesExist.ShouldBeTrue();
    }

    [Fact]
    public Task messages_and_endpoints_work() => fixture.Host.RoundTrip();
}
