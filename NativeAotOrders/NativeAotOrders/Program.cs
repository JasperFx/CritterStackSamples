using System.Diagnostics.CodeAnalysis;
using JasperFx;
using JasperFx.CodeGeneration;
using JasperFx.Events.Projections;
using Marten;
using NativeAotOrders.Orders;
using Npgsql;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;

namespace NativeAotOrders;

public class Program
{
    // An explicit Main, because a top-level Program.cs has nowhere to put these. The JasperFx command line keeps
    // its trimming annotations for assemblies built without JasperFx.SourceGenerator; this one is built with it
    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
        Justification = "JasperFx.SourceGenerator registers the commands, their factories and their input parsers")]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode",
        Justification = "Pre-generated code is loaded in Static mode; nothing is compiled at runtime")]
    public static async Task<int> Main(string[] args)
    {
        // The slim builder is the one meant for Native AOT
        var builder = WebApplication.CreateSlimBuilder(args);

        var connectionString = builder.Configuration.GetConnectionString("postgres")
                               ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

        // HTTP request and response bodies
        builder.Services.ConfigureHttpJsonOptions(o =>
            o.SerializerOptions.TypeInfoResolverChain.Insert(0, OrdersJsonContext.Default));

        // Development compiles handlers at startup with Roslyn. Production loads the code that
        // `dotnet run -- codegen write` put in Internal/Generated, and fails at startup if any is missing
        builder.Services.CritterStackDefaults(opts =>
        {
            opts.Development.GeneratedCodeMode = TypeLoadMode.Dynamic;
            opts.Production.GeneratedCodeMode = TypeLoadMode.Static;
            opts.Production.AssertAllPreGeneratedTypesExist = true;
        });

        builder.Services.AddMarten(opts =>
            {
                opts.Connection(connectionString);
                opts.DatabaseSchemaName = "orders";

                opts.CreateDatabasesForTenants(c =>
                    c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                        .ForTenant()
                        .CheckAgainstPgDatabase());

                // Documents and events
                opts.UseSystemTextJsonForSerialization(configure: o =>
                    o.TypeInfoResolverChain.Insert(0, OrdersJsonContext.Default));

                // Name every document and event type here. A mapping first asked for at runtime has no
                // native code behind it
                opts.Schema.For<ShipmentNotice>();
                opts.Events.AddEventType<OrderPlaced>();
                opts.Events.AddEventType<OrderShipped>();

                // The two-argument form names the identity type, so nothing is closed over it at runtime
                opts.Projections.Snapshot<Order, Guid>(SnapshotLifecycle.Inline);
            })
            .IntegrateWithWolverine()
            .ApplyAllDatabaseChangesOnStartup();

        builder.Host.UseWolverine(opts =>
        {
            opts.ServiceName = "native-aot-orders";

            // Message bodies in the durable inbox and outbox
            opts.UseSystemTextJsonForSerialization(OrdersJsonContext.Default);

            opts.Policies.AutoApplyTransactions();
            opts.Policies.UseDurableLocalQueues();
        });

        builder.Services.AddWolverineHttp();

        var app = builder.Build();

        // Before RunJasperFxCommands, so `codegen write` sees the endpoints
        app.MapWolverineEndpoints();

        return await app.RunJasperFxCommands(args);
    }
}
