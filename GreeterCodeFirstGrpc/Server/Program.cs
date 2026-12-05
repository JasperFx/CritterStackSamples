using GreeterCodeFirstGrpc.Messages;
using JasperFx;
using ProtoBuf.Grpc.Server;
using Wolverine;
using Wolverine.Grpc;

var builder = WebApplication.CreateBuilder(args);

// The plain HTTP/2 endpoint gRPC needs (no dev certificate) is in appsettings.json, under Kestrel
builder.Host.UseWolverine();

// Code-first gRPC is protobuf-net.Grpc's host, AddCodeFirstGrpc(), not AddGrpc(). No service class is
// registered: naming the contract is all Wolverine needs to generate and map its implementation
builder.Services.AddCodeFirstGrpc();
builder.Services.AddWolverineGrpc(grpc => grpc.IncludeCodeFirstContract<IGreeterCodeFirstService>());

var app = builder.Build();
app.UseRouting();
app.MapWolverineGrpcServices();

return await app.RunJasperFxCommands(args);

public partial class Program;
