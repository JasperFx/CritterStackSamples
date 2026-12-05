using Google.Rpc;
using GreeterWithGrpcErrors.Server;
using Grpc.Core;
using JasperFx;
using ProtoBuf.Grpc.Server;
using Wolverine;
using Wolverine.FluentValidation;
using Wolverine.FluentValidation.Grpc;
using Wolverine.Grpc;

var builder = WebApplication.CreateBuilder(args);

// The plain HTTP/2 endpoint gRPC needs (no dev certificate) is in appsettings.json, under Kestrel
builder.Host.UseWolverine(opts =>
{
    // FluentValidation as handler middleware. A failed validation throws ValidationException, which
    // reaches the gRPC exception interceptor like any other exception
    opts.UseFluentValidation();

    // Opt in to google.rpc.Status details, carried in the grpc-status-details-bin trailer. MapException
    // gives the domain exception its own status code and a structured PreconditionFailure
    opts.UseGrpcRichErrorDetails(cfg =>
    {
        cfg.MapException<GreetingForbiddenException>(
            StatusCode.FailedPrecondition,
            (ex, _) =>
            [
                new PreconditionFailure
                {
                    Violations =
                    {
                        new PreconditionFailure.Types.Violation
                        {
                            Type = "policy.banned_name",
                            Subject = ex.Subject,
                            Description = ex.Reason
                        }
                    }
                }
            ]);
    });

    // ValidationException -> google.rpc.BadRequest, one FieldViolation per failure. The gRPC counterpart
    // to ValidationProblemDetails on the HTTP side
    opts.UseFluentValidationGrpcErrorDetails();
});

builder.Services.AddCodeFirstGrpc();
builder.Services.AddWolverineGrpc();

var app = builder.Build();
app.UseRouting();

// Finds GreeterGrpcService by its 'GrpcService' suffix
app.MapWolverineGrpcServices();

return await app.RunJasperFxCommands(args);

public partial class Program;
