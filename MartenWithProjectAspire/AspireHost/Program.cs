var builder = DistributedApplication.CreateBuilder(args);

var postgresdb = builder.AddPostgres("marten");

// WaitFor holds each service back until PostgreSQL reports healthy, so neither one starts
// against a database that isn't accepting connections yet
builder.AddProject<Projects.EventPublisher>("publisher")
    .WithReference(postgresdb)
    .WaitFor(postgresdb);

builder.AddProject<Projects.TripBuildingService>("trip-building")
    .WithReference(postgresdb)
    .WaitFor(postgresdb);

builder.Build().Run();
