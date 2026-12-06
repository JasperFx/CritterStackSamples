using Npgsql;
using Weasel.Postgresql;
using Weasel.Postgresql.Migrations;

namespace MultiTenantedTodoService;

// Creates Wolverine's main database (ConnectionStrings:postgres) if it doesn't exist yet. Program.cs
// puts this hosted service first, so it runs before anything else touches a database.
//
// Marten's CreateDatabasesForTenants() creates the tenant databases, but the main database isn't a
// Marten tenant, so nothing in Marten creates it.
public class CreateDatabases(string connectionString) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var databaseName = builder.Database!;
        builder.Database = "postgres";

        await using var conn = new NpgsqlConnection(builder.ConnectionString);
        await conn.OpenAsync(cancellationToken);

        if (!await conn.DatabaseExists(databaseName, cancellationToken))
        {
            await new DatabaseSpecification().BuildDatabase(conn, databaseName, cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
