namespace NServiceBusWorkflows;

// What a host needs beyond the sagas and handlers: transport, persistence for the sagas and timeouts, a serializer,
// where each command goes, and the retry policy
public static class WorkflowEndpoint
{
    public static EndpointConfiguration Configure(string name, string storageDirectory)
    {
        var endpoint = new EndpointConfiguration(name);
        endpoint.UseSerialization<SystemJsonSerializer>();

        var transport = new LearningTransport { StorageDirectory = storageDirectory };
        endpoint.UseTransport(transport).RouteToEndpoint(typeof(WorkflowEndpoint).Assembly, name);
        endpoint.UsePersistence<LearningPersistence>().SagaStorageDirectory(Path.Combine(storageDirectory, ".sagas"));

        var recoverability = endpoint.Recoverability();
        recoverability.Immediate(immediate => immediate.NumberOfRetries(2));
        recoverability.Delayed(delayed => delayed.NumberOfRetries(0));

        return endpoint;
    }
}
