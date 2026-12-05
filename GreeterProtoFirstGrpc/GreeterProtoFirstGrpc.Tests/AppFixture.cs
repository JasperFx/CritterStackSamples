using Alba;
using Grpc.Net.Client;
using JasperFx.CommandLine;

namespace GreeterProtoFirstGrpc.Tests;

/// <summary>
///     Runs the Server in process on ASP.NET Core's TestServer, and opens a real gRPC channel to it over the
///     TestServer's in-memory HTTP handler. Every call goes through HTTP/2 framing, protobuf serialization and
///     the Wolverine-generated GreeterGrpcService subclass, exactly as it would from the console client
/// </summary>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;
    public GrpcChannel Channel { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;
        Host = await AlbaHost.For<Program>();

        Channel = GrpcChannel.ForAddress(Host.Server.BaseAddress, new GrpcChannelOptions
        {
            HttpHandler = Host.Server.CreateHandler()
        });
    }

    public async ValueTask DisposeAsync()
    {
        Channel.Dispose();
        await Host.DisposeAsync();
    }
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
