// =============================================================================================
// Fleet.AmazonSqs AppHost — clone, open Fleet.AmazonSqs.sln, press F5.
//
// Aspire provisions LocalStack (the AWS emulator, SQS only) + Postgres containers, then launches the
// CritterWatch console and the monitored Trip trio. Every service reaches the console over the Amazon SQS
// control channel; the console's dashboard is the external HTTP endpoint.
// =============================================================================================

using Wolverine.Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

// ---- Infrastructure containers ----------------------------------------------------------------
// Wolverine's own LocalStack resource. It runs SQS (and SNS) only, waits on LocalStack's health endpoint,
// and binds the gateway to a RANDOM host port, so it never collides with another LocalStack on 4566. Every
// project that .WithReference()s it gets the gateway as the connection string "aws"
// (ConnectionStrings__aws = http://{host}:{port}), which is what UseAmazonSqsTransportUsingNamedConnection("aws")
// reads, plus AWS_ENDPOINT_URL, AWS_REGION and placeholder credentials.
var aws = builder.AddLocalStack("aws");

// ---- Infrastructure: Postgres -----------------------------------------------------------------
// The postgres image defaults to max_connections=100. Every monitored service here runs Marten + a
// Wolverine durability store (and, for the DB-queue flavors, the transport store too), each with its own
// Npgsql pool, and Wolverine's durable inbox/outbox work fans out across that pool: under this sample's
// steady trip-simulation traffic a DB-queue host settles at ~20 pooled connections and the whole fleet at
// ~70-90 (measured on both the July 2026 and August 2026 stacks — it is not a regression). That leaves no
// headroom: anything that makes a host retry (e.g. an undrained telemetry queue) tips it past 100, and
// the only symptom is "FATAL: sorry, too many clients already" in the Postgres log while telemetry
// silently stops. Raise the ceiling for the sample fleet.
var postgres = builder.AddPostgres("postgres")
    .WithArgs("-c", "max_connections=300");
// Resource name "critterstore" (NOT "critterwatch" — Aspire resource names are unique case-insensitive
// across types, and the console PROJECT below owns the name "critterwatch"). The 2nd arg keeps the actual
// Postgres database named "critterwatch" so the non-Aspire localhost fallback string still matches.
var db = postgres.AddDatabase("critterstore", "critterwatch");   // the CONSOLE's own store database.

// ---- The CritterWatch console ----------------------------------------------------------------
// Resource name MUST be "critterwatch": the shared test harness (CritterWatchAppHostFixture) waits on a
// resource by that exact name and builds its HttpClient against it. WithExternalHttpEndpoints surfaces
// the dashboard outside the Aspire proxy.
var console = builder.AddProject<Projects.CritterWatchConsole>("critterwatch")
    .WithReference(aws).WaitFor(aws)
    .WithReference(db).WaitFor(db)
    .WithExternalHttpEndpoints();

// ---- Monitored fleet: Trip trio ---------------------------------------------------------------
// Each service references LocalStack (for its control channel and its own queues) and the console's
// database server (the monitored services keep their OWN event stores in their OWN schemas on the same
// Postgres container). They wait for the console so the control queue exists first.
var tripService = builder.AddProject<Projects.TripService>("TripService")
    .WithReference(aws).WaitFor(aws)
    .WithReference(db).WaitFor(db)
    .WaitFor(console);

builder.AddProject<Projects.RepairShop>("RepairShop")
    .WithReference(aws).WaitFor(aws)
    .WithReference(db).WaitFor(db)
    .WaitFor(console);

// The publisher drives traffic into TripService — wait for it so the first burst isn't dropped.
builder.AddProject<Projects.TripPublisher>("TripPublisher")
    .WithReference(aws).WaitFor(aws)
    .WaitFor(tripService);

// ---- License propagation ----------------------------------------------------------------------
// CritterWatch's license-gated operator handlers (PauseProjection / RebuildProjection / DLQ ops / …)
// execute ON the monitored services. The AppHost may have JASPERFX__LICENSEKEY in its environment, but
// Aspire child processes don't inherit it — push it onto every project resource so operator actions work.
// Absent a key (e.g. CI), the fleet still boots and registers; only paid operator actions are gated.
var licenseKey = builder.Configuration["JasperFx:LicenseKey"]; // the environment provider turns JASPERFX__LICENSEKEY into JasperFx:LicenseKey
if (!string.IsNullOrWhiteSpace(licenseKey))
{
    foreach (var project in builder.Resources.OfType<Aspire.Hosting.ApplicationModel.ProjectResource>().ToList())
    {
        builder.CreateResourceBuilder(project).WithEnvironment("JASPERFX__LICENSEKEY", licenseKey);
    }
}

builder.Build().Run();
