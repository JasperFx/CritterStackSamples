using JasperFx;
using Wolverine;
using Wolverine.Grpc;

var builder = WebApplication.CreateBuilder(args);

// The plain HTTP/2 endpoint gRPC needs (no dev certificate) is in appsettings.json, under Kestrel
builder.Host.UseWolverine();

// Proto-first runs on the stock ASP.NET Core gRPC host, AddGrpc(), not the code-first one
builder.Services.AddGrpc();
builder.Services.AddWolverineGrpc();

var app = builder.Build();
app.UseRouting();

// Finds the abstract [WolverineGrpcService] stub, generates its concrete subclass and maps it
app.MapWolverineGrpcServices();

return await app.RunJasperFxCommands(args);

public partial class Program;
