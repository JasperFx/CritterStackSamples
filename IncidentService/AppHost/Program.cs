using JasperFx.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

#region sample_apphost_infrastructure

// A PostgreSQL container, and a database in it. The database's name, "incidents", is the name of
// the connection string every project that references it is given: ConnectionStrings__incidents
var incidents = builder.AddPostgres("postgres")
    .AddDatabase("incidents");

// A RabbitMQ container, with its management UI linked from the dashboard
var rabbitmq = builder.AddRabbitMQ("rabbitmq")
    .WithManagementPlugin();

#endregion

#region sample_apphost_incident_service

var incidentService = builder.AddProject<Projects.IncidentService>("incident-service")
    // WithReference hands the service the connection string. WaitFor holds the service
    // back until the resource is healthy
    .WithReference(incidents).WaitFor(incidents)
    .WithReference(rabbitmq).WaitFor(rabbitmq)

    #endregion

    #region sample_apphost_startup_gate

    // Before the service starts: build Marten's tables, Wolverine's tables and the RabbitMQ
    // queue. If this fails, the service doesn't start
    .WithJasperFxStartup(gates => gates.Run("resources", "setup"))

    #endregion

    #region sample_apphost_health_check

    // GET /health, mapped by MapCritterStackDefaultEndpoints() in the service
    .WithHttpHealthCheck("/health")

    #endregion

    #region sample_apphost_commands

    // describe, check-env and codegen preview as buttons on the dashboard, and with
    // IncludeMutatingCommands the ones that change something, behind a confirmation
    .WithJasperFxCommands(opts => opts.IncludeMutatingCommands = true);

    #endregion

#region sample_apphost_customer_portal

builder.AddProject<Projects.CustomerPortal>("customer-portal")
    .WithReference(rabbitmq).WaitFor(rabbitmq)
    // No point reporting problems before anybody is listening
    .WaitFor(incidentService)
    .WithHttpHealthCheck("/health");

#endregion

await builder.Build().RunAsync();
