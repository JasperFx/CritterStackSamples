using Alba;
using Grpc.Net.Client;
using JasperFx.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using OrderChainWithGrpc.Contracts;
using OrderChainWithGrpc.InventoryServer;
using OrderChainWithGrpc.OrderServer;
using Wolverine.Grpc.Client;

namespace OrderChainWithGrpc.Tests;

/// <summary>
///     Runs the whole chain in the test process: the InventoryServer and the OrderServer each on ASP.NET Core's
///     TestServer, with the OrderServer's typed IInventoryService client pointed at the InventoryServer's
///     in-memory handler instead of a socket. The test is the external caller, with a real gRPC channel to the
///     OrderServer.
/// </summary>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Inventory { get; private set; } = null!;
    public IAlbaHost Orders { get; private set; } = null!;
    public GrpcChannel Channel { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        JasperFxEnvironment.AutoStartHost = true;

        // Both projects have a top-level Program, so each host is named by a type in its own assembly
        Inventory = await AlbaHost.For<InventoryGrpcService>();
        var inventoryHandler = Inventory.Server.CreateHandler();

        Orders = await AlbaHost.For<OrderGrpcService>(builder => builder.ConfigureServices(services =>
        {
            // Wolverine builds the code-first client's GrpcChannel from these options, so the OrderServer
            // reaches the InventoryServer through its TestServer. Everything else about the client, the
            // propagation and exception interceptors included, is what runs in production
            services.Configure<WolverineGrpcCodeFirstClientOptions>(typeof(IInventoryService).FullName!,
                o => o.ChannelConfigurations.Add(channel => channel.HttpHandler = inventoryHandler));
        }));

        Channel = GrpcChannel.ForAddress(Orders.Server.BaseAddress, new GrpcChannelOptions
        {
            HttpHandler = Orders.Server.CreateHandler()
        });
    }

    public async ValueTask DisposeAsync()
    {
        Channel.Dispose();
        await Orders.DisposeAsync();
        await Inventory.DisposeAsync();
    }
}

[CollectionDefinition(nameof(AppCollection))]
public class AppCollection : ICollectionFixture<AppFixture>;
