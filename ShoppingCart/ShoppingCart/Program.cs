using JasperFx;
using Marten;
using Npgsql;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "cart";

        // Create the shopping_cart database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());

        // Every stream says which aggregate it belongs to
        opts.Events.UseMandatoryStreamTypeDeclaration = true;
    })
    .UseLightweightSessions()
    .IntegrateWithWolverine()

    // Build Marten's and Wolverine's tables when the application starts
    .ApplyAllDatabaseChangesOnStartup();

builder.Host.UseWolverine(opts =>
{
    // The Event Model's name: the declared definitions and the specifications join the model by it
    opts.ServiceName = "ShoppingCart";

    opts.Policies.AutoApplyTransactions();
});

builder.Services.AddWolverineHttp();

var app = builder.Build();

app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

// Exposed as partial so Alba can bootstrap the host in the specification project
public partial class Program;
