using AppWithMiddleware;
using JasperFx;
using JasperFx.Core;
using Marten;
using Npgsql;
using Wolverine;
using Wolverine.FluentValidation;
using Wolverine.Http;
using Wolverine.Marten;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("postgres")
                       ?? throw new InvalidOperationException("No ConnectionStrings:postgres configured");

builder.Services.AddMarten(opts =>
    {
        opts.Connection(connectionString);
        opts.DatabaseSchemaName = "accounts";

        // Create the app_with_middleware database itself if it isn't there yet
        opts.CreateDatabasesForTenants(c =>
            c.MaintenanceDatabase(new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" }.ConnectionString)
                .ForTenant()
                .CheckAgainstPgDatabase());
    })
    // This is the Wolverine integration for the outbox/inbox,
    // transactional middleware, and scheduled messages
    .IntegrateWithWolverine()

    // Build Marten's and Wolverine's tables when the application starts
    .ApplyAllDatabaseChangesOnStartup();

#region sample_registering_middleware_by_message_type
builder.Host.UseWolverine(opts =>
{
    // This middleware should be applied to all handlers where the
    // command type implements the IAccountCommand interface that is the
    // "detected" message type of the middleware
    opts.Policies.ForMessagesOfType<IAccountCommand>().AddMiddleware(typeof(AccountLookupMiddleware));

    opts.UseFluentValidation();

    // Every handler that touches Marten runs in a Marten transaction,
    // with Wolverine's outbox, and without a [Transactional] attribute
    opts.Policies.AutoApplyTransactions();

    // Explicit routing for the AccountUpdated
    // message handling. This has precedence over conventional routing
    opts.PublishMessage<AccountUpdated>()
        .ToLocalQueue("signalr")

        // Throw the message away if it's not successfully
        // delivered within 10 seconds
        .DeliverWithin(10.Seconds())

        // Not durable
        .BufferedInMemory();
});
#endregion

builder.Services.AddWolverineHttp();

var app = builder.Build();

// Accounts/AccountEndpoints.cs, plus two routes that hand the request
// body straight to Wolverine as a message
app.MapWolverineEndpoints(opts =>
{
    opts.SendMessage<CreditAccount>("/accounts/credit");
    opts.SendMessage<DebitAccount>("/accounts/debit");
});

// JasperFx's command line: `dotnet run -- describe`, `codegen preview` and the rest
return await app.RunJasperFxCommands(args);

public partial class Program;
