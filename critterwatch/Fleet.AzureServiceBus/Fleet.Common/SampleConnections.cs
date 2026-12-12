namespace Fleet.Common;

/// <summary>
/// Resolves the Postgres connection for each service's Marten event store, with a localhost fallback.
///
/// <para>
/// The Azure Service Bus namespace is not resolved here: Wolverine reads it itself through its named-connection overload,
/// from the connection string Aspire injects (or the project's appsettings.json when it runs on its own). Marten
/// has no such overload, and Wolverine's <c>UseWolverine(...)</c> callback doesn't hand us a configuration
/// object, so the event store reads the same <c>ConnectionStrings__critterstore</c> environment variable that
/// Aspire's <c>.WithReference(db)</c> injects.
/// </para>
///
/// <para>
/// Run a project on its own (no Aspire) and that env var is absent, so we fall back to the Postgres the
/// CritterWatch <c>docker compose</c> stack exposes on localhost, keeping every project independently F5-runnable.
/// </para>
/// </summary>
public static class SampleConnections
{
    // Matches the AppHost's `postgres.AddDatabase("critterstore", ...)` resource name (the console PROJECT
    // owns "critterwatch", so the DB resource, and thus this env-var key, is "critterstore").
    private const string PostgresEnvVar = "ConnectionStrings__critterstore";

    // The localhost fallback matches the port the CritterWatch docker-compose stack publishes.
    private const string PostgresFallback =
        "Host=localhost;Port=5432;Database=critterwatch;Username=postgres;Password=postgres";

    /// <summary>The Postgres connection string for the event store. Aspire's <c>critterstore</c> DB wins; else localhost.</summary>
    public static string Postgres() =>
        Environment.GetEnvironmentVariable(PostgresEnvVar) ?? PostgresFallback;
}
