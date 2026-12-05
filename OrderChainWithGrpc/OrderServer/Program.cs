using JasperFx;
using OrderChainWithGrpc.Contracts;
using ProtoBuf.Grpc.Server;
using Wolverine;
using Wolverine.Grpc;
using Wolverine.Grpc.Client;

var builder = WebApplication.CreateBuilder(args);

// The plain HTTP/2 endpoint gRPC needs (no dev certificate) is in appsettings.json, under Kestrel
builder.Host.UseWolverine(opts =>
{
    // A distinct service name, so the two servers' log lines are easy to tell apart
    opts.ServiceName = "OrderServer";
});

builder.Services.AddCodeFirstGrpc();

// The external caller names its tenant in a 'tenant-id' header. Wolverine puts it on this server's message
// context, and the typed client below carries it on to the InventoryServer
builder.Services.AddWolverineGrpc(grpc => grpc.TenantId.IsRequestHeaderValue("tenant-id"));

#region sample_order_chain_add_wolverine_grpc_client
// The one new registration line compared to a normal Wolverine gRPC server. Wolverine resolves
// IInventoryService into any handler (like PlaceOrderHandler) that asks for it, routes the call
// through the typed gRPC client, and stamps envelope headers automatically. No GrpcChannel, no
// Metadata wiring, no custom interceptors.
builder.Services.AddWolverineGrpcClient<IInventoryService>(o =>
{
    // http://localhost:5007 in appsettings.json
    o.Address = new Uri(builder.Configuration["InventoryServer:Url"]!);
});
#endregion

var app = builder.Build();
app.UseRouting();

// Finds OrderGrpcService by its 'GrpcService' suffix
app.MapWolverineGrpcServices();

return await app.RunJasperFxCommands(args);

public partial class Program;
