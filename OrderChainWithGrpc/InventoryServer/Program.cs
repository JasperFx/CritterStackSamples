using JasperFx;
using ProtoBuf.Grpc.Server;
using Wolverine;
using Wolverine.Grpc;

var builder = WebApplication.CreateBuilder(args);

// The plain HTTP/2 endpoint gRPC needs (no dev certificate) is in appsettings.json, under Kestrel
builder.Host.UseWolverine(opts =>
{
    // A distinct service name, so the two servers' log lines are easy to tell apart
    opts.ServiceName = "InventoryServer";
});

builder.Services.AddCodeFirstGrpc();

// Since Wolverine 7 a server ignores a caller's tenant-id header unless it trusts it. The only caller here
// is the OrderServer, our own service on a private network, so this server trusts the header it stamps
builder.Services.AddWolverineGrpc(grpc => grpc.TrustTenantIdHeader = true);

var app = builder.Build();
app.UseRouting();

// Finds InventoryGrpcService by its 'GrpcService' suffix
app.MapWolverineGrpcServices();

return await app.RunJasperFxCommands(args);

public partial class Program;
