using CritterCrush.BookingAppointments;
using CritterCrush.CheckingApplicationStatus;
using CritterCrush.FosteringADog;
using CritterCrush.ResumingADraftApplication;
using CritterCrush.ShelterManagingListings;
using CritterCrush.ShelterReviewsApplication;
using CritterCrush.SurrenderingYourDog;
using CritterCrush.TheShelterRescueOrgSigningUp;
using CritterCrush.TheWouldBeAdopter;
using CritterCrush.VolunteerShiftRoster;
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
        opts.Projections.Snapshot<Application>(SnapshotLifecycle.Inline);
        opts.Projections.Snapshot<DraftApplication>(SnapshotLifecycle.Inline);
        opts.Projections.Snapshot<Shift>(SnapshotLifecycle.Inline);

        // An approved adoption application, keyed by the listing it is for. Inline, because UpdateListingStatus
        // decides on it: ShelterReviewsApplication's approval does not cascade into the listing's own status.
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

        // What a would-be adopter browses and a dog's profile page: one row per listing, from the listing's stream.
        opts.Projections.Snapshot<AdoptionListings>(SnapshotLifecycle.Async);
        opts.Projections.Snapshot<DogProfile>(SnapshotLifecycle.Async);

        // The shelter's review queue and the applicant's status page: one row per application, from its own stream.
        opts.Projections.Snapshot<PendingApplicationsQueue>(SnapshotLifecycle.Async);
        opts.Projections.Snapshot<ApplicationStatus>(SnapshotLifecycle.Async);

        // The member's own draft applications: one row per draft, from the draft's own stream.
        opts.Projections.Snapshot<DraftApplications>(SnapshotLifecycle.Async);

        // The volunteer's open shifts and the staff's roster: one row per shift, from the shift's own stream.
        opts.Projections.Snapshot<OpenShifts>(SnapshotLifecycle.Async);
        opts.Projections.Snapshot<ShiftRoster>(SnapshotLifecycle.Async);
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
