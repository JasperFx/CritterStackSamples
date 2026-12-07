using FitnessStudioDcb;
using FitnessStudioDcb.Members;
using JasperFx;
using JasperFx.Events;
using JasperFx.Events.Projections;
using Marten;
using Npgsql;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "fitness_studio";

        // Create the fitness_studio_dcb database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());

        #region sample_fitness_studio_tag_registration

        // Register the tag types. A [DcbTag] member, a tag rule or a WithTag() never registers one, and an event
        // carrying a tag of an unregistered type throws when it is appended. The default storage mode, TagTables,
        // lets one event carry several values of one tag type, which ClassCancelled needs
        opts.Events.RegisterTagType<ClassId>("studio_class");
        opts.Events.RegisterTagType<MemberId>("member");

        #endregion

        #region sample_fitness_studio_tag_rules

        // A typed tag rule: the second type argument is the tag type the rule produces, so describe-event-model
        // can report the tag on SpotBooked. SpotBooked's class tag comes from its [DcbTag] member.
        // TODO: the typed TagWith<TEvent, TTag> overloads are declared on opts.Events itself in the next Marten 10
        // RC (marten#6243). Marten 10.0.0-rc.5 has them only on EventRegistry, which opts.Events is; drop the cast then
        ((EventRegistry)opts.Events).TagWith<SpotBooked, MemberId>(e => new MemberId(e.Member));

        // The untyped form tags exactly the same way, but returns object, so nothing outside the rule knows which
        // tag type it adds: describe-event-model can't show MemberJoined's tag. Prefer the typed form; this one is
        // here to show the difference
        opts.Events.TagWith<MemberJoined>(e => new MemberId(e.Member));

        #endregion

        #region sample_fitness_studio_projection_registration

        // A multi-stream projection grouped by the MemberId tag, kept up to date in the same transaction as the
        // events. It could run Async just as well: the daemon reads the stored tags back
        opts.Projections.Add<MemberActivityProjection>(ProjectionLifecycle.Inline);

        #endregion
    })
    .UseLightweightSessions()

    // The transactional outbox, and Marten's middleware for handlers and endpoints
    .IntegrateWithWolverine()

    // Build Marten's and Wolverine's tables when the application starts
    .ApplyAllDatabaseChangesOnStartup();

builder.Host.UseWolverine(opts =>
{
    opts.Policies.AutoApplyTransactions();

    #region sample_fitness_studio_retry_policy

    // A message handler whose consistency boundary moved between its read and its write: read the boundary
    // again and decide again. An HTTP endpoint answers 409 Conflict instead
    opts.OnException<DcbConcurrencyException>().RetryTimes(3);

    #endregion
});

builder.Services.AddWolverineHttp();

var app = builder.Build();

app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

// Exposed as partial so Alba can bootstrap the host in the test project
public partial class Program;
