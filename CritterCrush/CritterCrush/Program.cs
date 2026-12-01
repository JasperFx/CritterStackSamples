using CritterCrush.BookingAppointments;
using CritterCrush.FosteringADog;
using CritterCrush.ShelterManagingListings;
using CritterCrush.SurrenderingYourDog;
using CritterCrush.TheShelterRescueOrgSigningUp;
using CritterCrush.VolunteeringAndHomeChecks;
using JasperFx;
using JasperFx.Events.Daemon;
using JasperFx.Events.Projections;
using Marten;
using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddWolverineHttp();

var connection = builder.Configuration.GetConnectionString("Marten")
                 ?? "Host=localhost;Port=5433;Database=crittercrush;Username=postgres;Password=postgres";

builder.Services.AddMarten((StoreOptions opts) =>
    {
        opts.Connection(connection);
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(connection.Replace("Database=crittercrush", "Database=postgres"))
                .ForTenant()
                .CheckAgainstPgDatabase());
        opts.DatabaseSchemaName = builder.Configuration["Marten:SchemaName"] ?? "crittercrush";

        // The write models read back by id get an Inline snapshot: a caller's next GET sees their own write,
        // and the automation decides against committed state.
        opts.Projections.Snapshot<Appointment>(SnapshotLifecycle.Inline);
        opts.Projections.Snapshot<VolunteerApplication>(SnapshotLifecycle.Inline);
        opts.Projections.Snapshot<HomeCheck>(SnapshotLifecycle.Inline);
        opts.Projections.Snapshot<FosterApplication>(SnapshotLifecycle.Inline);
        opts.Projections.Snapshot<Surrender>(SnapshotLifecycle.Inline);
        opts.Projections.Snapshot<Shelter>(SnapshotLifecycle.Inline);
        opts.Projections.Snapshot<DogListing>(SnapshotLifecycle.Inline);

        // An approved adoption application, keyed by the listing it is for. Inline, because UpdateListingStatus
        // decides on it: the approval comes from ShelterReviewsApplication, which is not built here.
        opts.Projections.Add<ListingAdoptionProjection>(ProjectionLifecycle.Inline);

        // The two appointment views are multi-stream (one document per shelter, one per owner) and async: an
        // unfilled Apply then stops only the projection, never every command's write transaction.
        opts.Projections.Add<AppointmentsQueueProjection>(ProjectionLifecycle.Async);
        opts.Projections.Add<MyAppointmentsProjection>(ProjectionLifecycle.Async);

        // The three admin queues are single-stream, one row per application or request, keyed by its identity.
        opts.Projections.Snapshot<VolunteerApplicationsQueue>(SnapshotLifecycle.Async);
        opts.Projections.Snapshot<FosterApplicationsQueue>(SnapshotLifecycle.Async);
        opts.Projections.Snapshot<SurrenderReviewQueue>(SnapshotLifecycle.Async);

        // A shelter's dog listings: one row per listing, single-stream, selected by the shelter it belongs to.
        opts.Projections.Snapshot<ShelterDogListings>(SnapshotLifecycle.Async);
    })
    .IntegrateWithWolverine(m => m.UseFastEventForwarding = true)
    .AddAsyncDaemon(DaemonMode.Solo)
    .UseLightweightSessions()
    .ApplyAllDatabaseChangesOnStartup();

builder.Host.UseWolverine(opts =>
{
    opts.ServiceName = "CritterCrush";
    opts.Policies.AutoApplyTransactions();
    opts.Policies.UseDurableLocalQueues();
});

var app = builder.Build();
app.MapWolverineEndpoints();
return await app.RunJasperFxCommands(args);

public partial class Program;
