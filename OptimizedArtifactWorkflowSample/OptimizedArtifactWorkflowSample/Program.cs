using JasperFx;
using JasperFx.CodeGeneration;
using Marten;
using Npgsql;
using OptimizedArtifactWorkflowSample;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

var marten = builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "optimized";

        // Register every document type up front. In Development Marten would create a missing table on
        // first use, but in Production it creates nothing, so the deployment step has to know them all
        opts.Schema.For<ReceivedMessage>();

        // Create the optimized_artifact_workflow_sample database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());
    })
    .IntegrateWithWolverine();

if (builder.Environment.IsDevelopment())
{
    // Create the database, and apply the whole schema, before anything else in the application
    // touches it. Never in Production, where the schema is a deployment step
    marten.ApplyAllDatabaseChangesOnStartup();
}

builder.Host.UseWolverine(opts =>
{
    opts.Policies.AutoApplyTransactions();

    opts.PublishMessage<TrackedMessage>()
        .ToLocalQueue("tracked")
        .UseDurableInbox();
});

builder.Services.AddWolverineHttp();

// The "optimized artifact workflow": one place that says how every Critter Stack tool (Wolverine, and
// Marten here) treats its generated code and its database objects, in Development and everywhere else
builder.Services.CritterStackDefaults(x =>
{
    // Development: generate the handler and endpoint code in memory the first time it is needed, and
    // create or update the database schema (Marten's and Wolverine's tables) as the application starts.
    // These are the defaults, shown for completeness
    x.Development.GeneratedCodeMode = TypeLoadMode.Dynamic;
    x.Development.ResourceAutoCreate = AutoCreate.CreateOrUpdate;

    // Production (any other environment): load the code that `dotnet run -- codegen write` put in
    // Internal/Generated, never compile anything at runtime, and leave the database alone. The schema
    // is applied at deployment time instead, with `dotnet run -- resources setup` or `db-apply`.
    // Wolverine 7 already defaults to the first and third of these in Production; Marten doesn't
    x.Production.GeneratedCodeMode = TypeLoadMode.Static;
    x.Production.ResourceAutoCreate = AutoCreate.None;

    // Fail at startup, naming every missing type, if the pre-generated code is out of date
    x.Production.AssertAllPreGeneratedTypesExist = true;
});

var app = builder.Build();

app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

public partial class Program;
