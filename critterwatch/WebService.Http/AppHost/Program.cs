// =============================================================================================
// WebService.Http AppHost — clone, open WebService.Http.sln, press F5.
//
// Aspire provisions a single Postgres container, then launches the CritterWatch console and the monitored
// OrderService. There is NO broker: the OrderService reaches the console over Wolverine's HTTP transport,
// so the only infrastructure dependency is Postgres. The console's dashboard is the external HTTP endpoint.
// =============================================================================================

var builder = DistributedApplication.CreateBuilder(args);

// ---- Infrastructure: Postgres only ------------------------------------------------------------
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
var db = postgres.AddDatabase("critterstore", "critterwatch");

// ---- Prometheus: per-route HTTP traffic (#621) -------------------------------------------------
// The OrderService PUSHES ASP.NET Core's http.server.request.duration (and Wolverine's own meter) here over OTLP,
// and the console reads it back as its metrics data source: the HTTP tab's Rate / p95 / 5xx columns and the
// Traffic card on an endpoint's detail page. --web.enable-otlp-receiver turns on Prometheus's OTLP endpoint
// (/api/v1/otlp/v1/metrics); pushing means Prometheus needs no scrape target, so nothing depends on the ports
// Aspire assigns. The other two arguments repeat the image's defaults, which WithArgs would otherwise replace.
var prometheus = builder.AddContainer("prometheus", "prom/prometheus", "v3.17.0")
    .WithArgs("--config.file=/etc/prometheus/prometheus.yml", "--storage.tsdb.path=/prometheus", "--web.enable-otlp-receiver")
    .WithHttpEndpoint(targetPort: 9090, name: "http");
var prometheusUrl = prometheus.GetEndpoint("http");

// ---- The CritterWatch console -----------------------------------------------------------------
// Resource name MUST be "critterwatch": the shared test harness (CritterWatchAppHostFixture) waits on a
// resource by that exact name and builds its HttpClient against it. WithExternalHttpEndpoints surfaces the
// dashboard — AND the HTTP-transport receive routes — outside the Aspire proxy.
var console = builder.AddProject<Projects.CritterWatchConsole>("critterwatch")
    .WithReference(db).WaitFor(db)
    .WithEnvironment("PROMETHEUS_URL", prometheusUrl).WaitFor(prometheus)
    .WithExternalHttpEndpoints();

// ---- The monitored OrderService ----------------------------------------------------------------
// .WithReference(console) injects Aspire service discovery for the console's http endpoint
// (services__critterwatch__http__0) — that's the base URL the OrderService POSTs its telemetry to over the
// HTTP transport. .WaitFor(console) so the console's receive routes exist before the service registers.
builder.AddProject<Projects.OrderService>("OrderService")
    .WithReference(db).WaitFor(db)
    .WithEnvironment("PROMETHEUS_URL", prometheusUrl).WaitFor(prometheus)
    .WithReference(console).WaitFor(console)
    .WithExternalHttpEndpoints();   // expose the Orders API so the Tests battery can hit it directly.

// ---- License propagation ----------------------------------------------------------------------
// CritterWatch's license-gated operator handlers execute ON the monitored service. Aspire child processes
// don't inherit the AppHost's env, so push JASPERFX__LICENSEKEY onto every project resource. Absent a key
// (e.g. CI) the fleet still boots and registers; only paid operator actions are gated.
var licenseKey = builder.Configuration["JasperFx:LicenseKey"]; // the environment provider turns JASPERFX__LICENSEKEY into JasperFx:LicenseKey
if (!string.IsNullOrWhiteSpace(licenseKey))
{
    foreach (var project in builder.Resources.OfType<Aspire.Hosting.ApplicationModel.ProjectResource>().ToList())
    {
        builder.CreateResourceBuilder(project).WithEnvironment("JASPERFX__LICENSEKEY", licenseKey);
    }
}

builder.Build().Run();
