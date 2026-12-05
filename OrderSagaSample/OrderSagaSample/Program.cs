#region sample_bootstrapping_order_saga_sample
using JasperFx;
using Marten;
using Npgsql;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

// Adding Marten
builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "orders";

        // Create the order_saga_sample database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());
    })

    // Adding the Wolverine integration for Marten. This is all it takes
    // for Marten to store the Order saga, and to be Wolverine's inbox and outbox
    .IntegrateWithWolverine()

    // Build the schema (Marten's and Wolverine's tables) when the application starts
    .ApplyAllDatabaseChangesOnStartup();

// The defaults are good enough here
builder.Host.UseWolverine();

builder.Services.AddWolverineHttp();

var app = builder.Build();

// The HTTP endpoints are in Orders/OrderEndpoints.cs
app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

#endregion

public partial class Program;
