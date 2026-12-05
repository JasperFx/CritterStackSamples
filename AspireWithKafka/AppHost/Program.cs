var builder = DistributedApplication.CreateBuilder(args);

// A Kafka container. The name "kafka" becomes the connection string key (the bootstrap servers
// address) injected into every referenced project as ConnectionStrings__kafka
var kafka = builder.AddKafka("kafka")
    // Kafka UI, linked from the kafka resource on the dashboard
    .WithKafkaUI();

builder.AddProject<Projects.AspireWithKafka_Consumer>("consumer")
    .WithReference(kafka)
    // WaitFor holds the consumer until Kafka is healthy, so Wolverine's AutoProvision()
    // always finds a broker to create the topic on
    .WaitFor(kafka)
    // GET /health, mapped by MapCritterStackDefaultEndpoints() in the service
    .WithHttpHealthCheck("/health");

builder.AddProject<Projects.AspireWithKafka_Publisher>("publisher")
    .WithReference(kafka)
    .WaitFor(kafka)
    .WithHttpHealthCheck("/health");

await builder.Build().RunAsync();
