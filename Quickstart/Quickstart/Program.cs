#region sample_quickstart_program
using JasperFx;
using Quickstart;
using Wolverine;
using Wolverine.Http;

var builder = WebApplication.CreateBuilder(args);

// The almost inevitable inclusion of OpenApi:)
builder.Services.AddOpenApi();

// For now, this is enough to integrate Wolverine into
// your application, but there'll be *many* more
// options later of course :-)
builder.Host.UseWolverine();

// Wolverine.Http, Wolverine's own way of writing HTTP endpoints
builder.Services.AddWolverineHttp();

// Some in memory services for our application, the
// only thing that matters for now is that these are
// systems built by the application's IoC container
builder.Services.AddSingleton<UserRepository>();
builder.Services.AddSingleton<IssueRepository>();
builder.Services.AddSingleton<EmailGateway>();

var app = builder.Build();

// An endpoint to create a new issue. The request body goes
// straight to the CreateIssue message handler
app.MapPostToWolverine<CreateIssue>("/issues/create");

// An endpoint to assign an issue to an existing user, the same way
app.MapPostToWolverine<AssignIssue>("/issues/assign");

// Every [WolverineGet] (or [WolverinePost]...) method in the application
app.MapWolverineEndpoints();

app.MapOpenApi();

// Opt into using JasperFx for command line parsing
// to unlock built in diagnostics and utility tools within
// your Wolverine application
return await app.RunJasperFxCommands(args);

#endregion

// So the tests can bootstrap the application with Alba
public partial class Program;
