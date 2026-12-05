using JasperFx;
using Messages;
using RetailClient.Shopping;
using Wolverine;
using Wolverine.Http;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

var rabbitmq = builder.Configuration.GetConnectionString("rabbitmq")
               ?? throw new InvalidOperationException("No ConnectionStrings:rabbitmq configured");

builder.Services.AddSingleton<OrderBoard>();

builder.Host.UseWolverine(opts =>
{
    opts.ServiceName = "RetailClient";

    opts.UseRabbitMq(new Uri(rabbitmq))
        .AutoProvision()

        // This service's own queue on the Orders service's outcomes exchange
        .DeclareExchange("order-management.order-outcomes", exchange =>
        {
            exchange.ExchangeType = ExchangeType.Fanout;
            exchange.BindQueue("order-management.retail-client");
        });

    // Commands go to the Orders service's queue. The reply to a PlaceOrder comes back on a response
    // queue Wolverine declares for this node
    opts.PublishMessage<PlaceOrder>().ToRabbitQueue("order-management.orders");

    opts.ListenToRabbitQueue("order-management.retail-client");
});

builder.Services.AddWolverineHttp();

var app = builder.Build();

app.MapWolverineEndpoints();

return await app.RunJasperFxCommands(args);

public partial class Program;
