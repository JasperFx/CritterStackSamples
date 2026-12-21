using CustomerPortal;
using HelpDesk.Messages;
using JasperFx;
using Wolverine;
using Wolverine.RabbitMQ;

#region sample_customer_portal_setup

var builder = WebApplication.CreateBuilder(args);

builder.UseWolverineFromAspire(opts =>
{
    // The same broker as the incident service, by the same name
    opts.UseRabbitMqUsingNamedConnection("rabbitmq").AutoProvision();

    opts.PublishMessage<ReportProblem>().ToRabbitQueue("problems");
});

// Reports a problem every few seconds, so there is always something to look at on the dashboard
builder.Services.AddHostedService<ProblemReporter>();

var app = builder.Build();

app.MapCritterStackDefaultEndpoints();

return await app.RunJasperFxCommands(args);

#endregion

public partial class Program;
