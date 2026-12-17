using Alba;
using Bobcat.Runtime;
using HotelManagement.Infrastructure;
using HotelManagement.Specs.Support;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Tracking;

namespace HotelManagement.Specs;

/// <summary>
/// The application under test: its own host, configured as it is in production and started once for
/// every specification. Alba needs the application's Program to be public, so the application
/// declares <c>public partial class Program;</c>.
/// </summary>
/// <remarks>
/// The specifications use the application's own database and schema, so the data a failing
/// specification leaves behind is where a developer would look for it.
/// </remarks>
public class AppFixture : IAsyncLifetime
{
    public IAlbaHost Host { get; private set; } = null!;

    public async ValueTask InitializeAsync()
        => Host = await AlbaHost.For<Program>(x => x.ConfigureServices(services =>
        {
            // The application talks to the Weekly clock, Partner systems, Payment gateway, Email gateway, and Guest phones systems through a transport; this stubs every
            // external transport out, so the specifications need no broker. Remove it to run them against a
            // real one, and track what goes out to it with IncludeExternalTransports()
            services.DisableAllExternalWolverineTransports();

            // The event store's projections run as Wolverine agents (UseWolverineManagedEventSubscriptionDistribution):
            // Wolverine in solo mode runs every one of them in this process. No store-side daemon here --
            // MartenDaemonModeIsSolo() or AddAsyncDaemon(...) would compete with them, and Wolverine refuses the host
            services.RunWolverineInSoloMode();

            // Under xUnit v3 the test project is the entry assembly, which Wolverine would otherwise
            // adopt as the application assembly, and then find no handlers or endpoints in
            services.ConfigureWolverine(opts => opts.ApplicationAssembly = typeof(Program).Assembly);

            // The decisions read "today" and "now" from the specification's clock (Bobcat 1.4+ reaches the whole host)
            services.ShareClock();

            // The gateways as each specification scripts them
            services.AddSingleton(Payments);
            services.AddSingleton<IPaymentGateway>(Payments);
            services.AddSingleton(Emails);
            services.AddSingleton<IEmailGateway>(Emails);
        }));

    public ScriptedPaymentGateway Payments { get; } = new();
    public ScriptedEmailGateway Emails { get; } = new();

    public async ValueTask DisposeAsync() { if (Host is not null) await Host.DisposeAsync(); }
}

/// <summary>
/// Every specification shares the one host and runs one at a time, because each resets the event store.
/// </summary>
[CollectionDefinition("HotelManagement")]
public class HotelManagementCollection : ICollectionFixture<AppFixture>;

/// <summary>
/// The base of every specification: the Given/When/Then vocabulary, and a reset before each test.
/// ResetAsync resets every event store the host registers (Marten, Polecat or Fisher), so each
/// specification starts from an empty store. Nothing is torn down afterwards, on purpose.
/// </summary>
[Collection("HotelManagement")]
public abstract class HotelManagementSpec(AppFixture app) : WolverineSpec(app.Host), IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>
/// The base of a specification whose act is an HTTP request or a query: the same host through Alba, with
/// WhenPosted, WhenReading and the response assertions of WolverineFx.Bobcat.Http, and the same reset.
/// </summary>
[Collection("HotelManagement")]
public abstract class HotelManagementHttpSpec(AppFixture app) : WolverineHttpSpec(app.Host), IAsyncLifetime
{
    protected AppFixture App { get; } = app;

    public virtual async ValueTask InitializeAsync()
    {
        // Also clears Wolverine's persisted envelopes (GH-6555), so a checkout timer one specification armed never
        // fires in the next: #56 item 6 needs no workaround
        await ResetAsync();
        App.Payments.Reset();
        App.Emails.Reset();
    }

    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;

    // The hotel's history: each booking's events on that booking's stream (BookingId is a stream identity), every
    // other event where a DCB boundary would put it, tagged by its [DcbTag] members either way
    [Given("the hotel's history holds {events}")]
    public async Task GivenHistory(params object[] events)
    {
        foreach (var @event in events)
        {
            var stream = @event switch
            {
                RoomBooked e => e.BookingId.Value,
                CheckedIn e => e.BookingId.Value,
                CheckedOut e => e.BookingId.Value,
                FolioSettled e => e.BookingId.Value,
                FolioSettlementFailed e => e.BookingId.Value,
                FolioSent e => e.BookingId.Value,
                _ => Guid.CreateVersion7()
            };
            await GivenEvents(stream, @event);
        }
    }

    [Given("the payment gateway approves the hold as {authorizationId}")]
    public void GivenTheHoldIsApproved(string authorizationId)
        => App.Payments.HoldReplies.Enqueue(new HoldReply(true, authorizationId));

    [Given("the payment gateway declines the hold")]
    public void GivenTheHoldIsDeclined()
        => App.Payments.HoldReplies.Enqueue(new HoldReply(false, null, "Card declined"));

    [Given("the payment gateway approves the capture")]
    public void GivenTheCaptureIsApproved() => App.Payments.CaptureReplies.Enqueue(new PaymentReply(true));

    [Given("the payment gateway declines the capture: {declineReason}")]
    public void GivenTheCaptureIsDeclined(string declineReason)
        => App.Payments.CaptureReplies.Enqueue(new PaymentReply(false, declineReason));

    [Given("the payment gateway approves the charge")]
    public void GivenTheChargeIsApproved() => App.Payments.ChargeReplies.Enqueue(new PaymentReply(true));

    [Given("the payment gateway declines the charge: {declineReason}")]
    public void GivenTheChargeIsDeclined(string declineReason)
        => App.Payments.ChargeReplies.Enqueue(new PaymentReply(false, declineReason));

    [Given("the email gateway accepts the email as {messageId}")]
    public void GivenTheEmailIsAccepted(string messageId) => App.Emails.Replies.Enqueue(new EmailReply(true, messageId));

    [Given("the email gateway does not accept the email")]
    public void GivenTheEmailIsNotAccepted() => App.Emails.Replies.Enqueue(new EmailReply(false, null));

    [Then("the payment gateway is asked {calls}")]
    public void ThenThePaymentGatewayIsAsked(params string[] calls)
        => SpecAssert.Check("payment gateway calls", string.Join("; ", App.Payments.CallsMade()), string.Join("; ", calls));

    [Then("the payment gateway is never asked")]
    public void ThenThePaymentGatewayIsNeverAsked()
        => SpecAssert.Check("payment gateway calls", string.Join("; ", App.Payments.CallsMade()), "");

    [Then("an email is sent to {to}, keyed by {idempotencyKey}")]
    public void ThenTheEmailIsSent(string to, Guid idempotencyKey)
        => SpecAssert.Check("emails sent", string.Join("; ", App.Emails.SentEmails().Select(x => $"{x.To} {x.IdempotencyKey}")),
            $"{to} {idempotencyKey}");

    [Then("no email is sent")]
    public void ThenNoEmailIsSent() => SpecAssert.Check("emails sent", App.Emails.SentEmails().Length, 0);

    // A refusal as the screen sees it: Howard's code, his sentence, and the status (round 4)
    [Then("the request is refused: {code}, \"{detail}\" ({status})")]
    public async Task ThenRefused(string code, string detail, int status = 400)
    {
        await ThenRefusedWithProblem(Specify<ProblemDetails>()
            .With(x => x.Title, code)
            .With(x => x.Detail, detail)
            .With(x => x.Status, status));
        ThenNoEvents();
    }
}
