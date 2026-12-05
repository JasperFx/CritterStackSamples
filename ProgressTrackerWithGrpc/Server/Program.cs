using JasperFx;
using ProgressTrackerWithGrpc.Messages;
using ProtoBuf.Grpc.Server;
using Wolverine;
using Wolverine.Grpc;

var builder = WebApplication.CreateBuilder(args);

// The plain HTTP/2 endpoint gRPC needs (no dev certificate) is in appsettings.json, under Kestrel
builder.Host.UseWolverine();

// Code-first gRPC with a generated implementation: naming the contract is all Wolverine needs. There's no
// service class in this project, only JobHandler
builder.Services.AddCodeFirstGrpc();
builder.Services.AddWolverineGrpc(grpc => grpc.IncludeCodeFirstContract<IProgressTrackerService>());

var app = builder.Build();
app.UseRouting();
app.MapWolverineGrpcServices();

return await app.RunJasperFxCommands(args);

public partial class Program;
