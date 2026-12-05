#region sample_bootstrapping_wolverine_http
using JasperFx;
using Marten;
using Npgsql;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

// Adding Marten for persistence
builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "todo";

        // Create the todo_web_service database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());
    })
    // Marten is Wolverine's transactional inbox and outbox
    .IntegrateWithWolverine()
    // Build the schema (Marten's and Wolverine's tables) when the application starts
    .ApplyAllDatabaseChangesOnStartup();

// Wolverine usage is required for WolverineFx.Http
builder.Host.UseWolverine(opts =>
{
    // This middleware will apply to the HTTP
    // endpoints as well
    opts.Policies.AutoApplyTransactions();

    // Setting up the outbox on all locally handled
    // background tasks
    opts.Policies.UseDurableLocalQueues();
});

builder.Services.AddOpenApi();

builder.Services.AddWolverineHttp();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Let's add in Wolverine HTTP endpoints to the routing tree
app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

#endregion

// So the tests can bootstrap the application with Alba
public partial class Program;
