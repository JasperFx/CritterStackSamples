var builder = DistributedApplication.CreateBuilder(args);

// A RabbitMQ container. The name "rabbitmq" becomes the connection string key injected into
// every referenced project as ConnectionStrings__rabbitmq (ConnectionStrings:rabbitmq in
// configuration)
var rabbitmq = builder.AddRabbitMQ("rabbitmq")
    // The management UI, linked from the rabbitmq resource on the dashboard
    .WithManagementPlugin();

builder.AddProject<Projects.AspireWithRabbitMq_Ponger>("ponger")
    .WithReference(rabbitmq)
    // WaitFor holds the ponger until RabbitMQ is healthy, so Wolverine's AutoProvision()
    // always finds a broker to provision against
    .WaitFor(rabbitmq)
    // The service maps /health through MapDefaultEndpoints() in ServiceDefaults/Extensions.cs,
    // and the dashboard reports it healthy once that endpoint answers
    .WithHttpHealthCheck("/health");

builder.AddProject<Projects.AspireWithRabbitMq_Pinger>("pinger")
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithHttpHealthCheck("/health");

await builder.Build().RunAsync();
