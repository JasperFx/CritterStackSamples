using JasperFx;
using PingPongWithGrpcStreaming.Ponger;
using ProtoBuf.Grpc.Server;
using Wolverine;
using Wolverine.Grpc;

var builder = WebApplication.CreateBuilder(args);

// The plain HTTP/2 endpoint gRPC needs (no dev certificate) is in appsettings.json, under Kestrel
builder.Host.UseWolverine();

// The code-first gRPC host (protobuf-net.Grpc), and Wolverine's gRPC adapter on top of it
builder.Services.AddCodeFirstGrpc();
builder.Services.AddWolverineGrpc();

builder.Services.AddSingleton<PingTracker>();

var app = builder.Build();
app.UseRouting();

// Finds PingStreamGrpcService by its 'GrpcService' suffix
app.MapWolverineGrpcServices();

return await app.RunJasperFxCommands(args);

public partial class Program;
