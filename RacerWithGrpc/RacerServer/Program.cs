#region sample_racer_server_bootstrapping

using JasperFx;
using ProtoBuf.Grpc.Server;
using RacerServer;
using Wolverine;
using Wolverine.Grpc;

var builder = WebApplication.CreateBuilder(args);

// gRPC needs HTTP/2. appsettings.json (under Kestrel) listens on plain HTTP/2 at http://localhost:5004, so
// the sample runs without a trusted dev certificate

// Each racer's current speed, kept across updates
builder.Services.AddSingleton<RaceState>();

builder.Host.UseWolverine();

// The code-first gRPC host, and Wolverine's gRPC adapter on top of it
builder.Services.AddCodeFirstGrpc();
builder.Services.AddWolverineGrpc();

var app = builder.Build();
app.UseRouting();

// Finds RacingGrpcService by its [WolverineGrpcService] marker (and its 'GrpcService' suffix)
app.MapWolverineGrpcServices();

return await app.RunJasperFxCommands(args);

#endregion

public partial class Program;
