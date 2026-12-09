using Alba;
using Bobcat.Engine;
using HotelManagement.Infrastructure;
using Marten;
using Wolverine.Bobcat.Http;

namespace HotelManagement.Specs.Support;

/// <summary>
/// The base of every hotel specification: the Given/When/Then vocabulary over Wolverine and Wolverine.HTTP, one host
/// shared by every specification, and an empty store and fresh gateways before each one.
/// </summary>
/// <remarks>
/// The model is a Dynamic Consistency Boundary model: no event belongs to an aggregate, and a decision reads the
/// events by tag. So a specification arranges "the hotel's history" on one stream of its own, with no aggregate type,
/// and the tag rules in Program.cs tag every event exactly as they tag the application's own appends.
/// </remarks>
[Collection("hotel")]
public abstract class HotelSpec(AppFixture fixture) : WolverineHttpSpec(fixture.Host), IAsyncLifetime
{
    /// <summary>The stream a specification arranges its history on. Which stream it is does not matter to a tag query.</summary>
    protected readonly Guid TheHotel = Guid.CreateVersion7();

    protected AppFixture Fixture { get; } = fixture;

    public async ValueTask InitializeAsync()
    {
        await ResetAsync();
        Fixture.Payments.Reset();
        Fixture.Emails.Reset();

        // Real time until a specification says otherwise with GivenToday or GivenNow
        Fixture.Clock.Follow(TimeProvider.System);

        // The first request to each endpoint compiles its chain at runtime, which can take a few seconds on a busy box
        Timeout = TimeSpan.FromSeconds(30);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    // ---- The payment gateway, a request/reply service. A specification states each reply up front -----------

    [Given("the payment gateway approves the hold as {authorizationId}")]
    public void GivenThePaymentGatewayApprovesTheHold(string authorizationId)
        => Fixture.Payments.HoldReply = new HoldReply(true, authorizationId);

    [Given("the payment gateway declines the hold")]
    public void GivenThePaymentGatewayDeclinesTheHold()
        => Fixture.Payments.HoldReply = new HoldReply(false, DeclineReason: "Card declined");

    [Given("the payment gateway approves the capture")]
    public void GivenThePaymentGatewayApprovesTheCapture()
        => Fixture.Payments.CaptureReply = new GatewayReply(true);

    [Given("the payment gateway declines the capture: {reason}")]
    public void GivenThePaymentGatewayDeclinesTheCapture(string reason)
        => Fixture.Payments.CaptureReply = new GatewayReply(false, reason);

    [Given("the payment gateway approves the charge")]
    public void GivenThePaymentGatewayApprovesTheCharge()
        => Fixture.Payments.ChargeReply = new GatewayReply(true);

    [Given("the payment gateway declines the charge: {reason}")]
    public void GivenThePaymentGatewayDeclinesTheCharge(string reason)
        => Fixture.Payments.ChargeReply = new GatewayReply(false, reason);

    [Then("the payment gateway was asked to hold {amount} on {cardToken}")]
    public void ThenAHoldWasRequested(decimal amount, string cardToken)
    {
        var holds = Fixture.Payments.RequestsFor(GatewayRequest.AuthorizeHold);
        SpecAssert.Check("holds requested", holds.Count, 1);
        if (holds.Count == 1)
        {
            SpecAssert.Check("card token", holds[0].Reference, cardToken);
            SpecAssert.Check("amount", holds[0].Amount, amount);
        }
    }

    [Then("the payment gateway was never asked for a hold")]
    public void ThenNoHoldWasRequested()
        => SpecAssert.Check("holds requested", Fixture.Payments.RequestsFor(GatewayRequest.AuthorizeHold).Count, 0);

    [Then("the payment gateway voided hold {authorizationId}")]
    public void ThenTheHoldWasVoided(string authorizationId)
    {
        var voids = Fixture.Payments.RequestsFor(GatewayRequest.VoidHold);
        SpecAssert.Check("holds voided", voids.Count, 1);
        if (voids.Count == 1) SpecAssert.Check("authorization id", voids[0].Reference, authorizationId);
    }

    [Then("the payment gateway captured {amount} of hold {authorizationId}")]
    public void ThenTheHoldWasCaptured(decimal amount, string authorizationId)
    {
        var captures = Fixture.Payments.RequestsFor(GatewayRequest.CaptureHold);
        SpecAssert.Check("captures", captures.Count, 1);
        if (captures.Count == 1)
        {
            SpecAssert.Check("authorization id", captures[0].Reference, authorizationId);
            SpecAssert.Check("amount", captures[0].Amount, amount);
        }
    }

    [Then("the payment gateway charged {amount} to {cardToken}")]
    public void ThenTheCardWasCharged(decimal amount, string cardToken)
    {
        var charges = Fixture.Payments.RequestsFor(GatewayRequest.ChargeCard);
        SpecAssert.Check("charges", charges.Count, 1);
        if (charges.Count == 1)
        {
            SpecAssert.Check("card token", charges[0].Reference, cardToken);
            SpecAssert.Check("amount", charges[0].Amount, amount);
        }
    }

    [Then("the payment gateway charged nothing")]
    public void ThenNothingWasCharged()
        => SpecAssert.Check("charges", Fixture.Payments.RequestsFor(GatewayRequest.ChargeCard).Count, 0);

    [Then("the payment gateway was never asked to settle")]
    public void ThenNothingWasSettled()
        => SpecAssert.Check("captures and charges",
            Fixture.Payments.RequestsFor(GatewayRequest.CaptureHold).Count + Fixture.Payments.RequestsFor(GatewayRequest.ChargeCard).Count, 0);

    // ---- The email gateway ------------------------------------------------------------------------------------

    [Given("the email gateway accepts the message as {messageId}")]
    public void GivenTheEmailGatewayAccepts(string messageId)
        => Fixture.Emails.Reply = new EmailReply(true, messageId);

    [Given("the email gateway does not accept the message")]
    public void GivenTheEmailGatewayRefuses()
        => Fixture.Emails.Reply = new EmailReply(false);

    [Then("the email gateway was given one email to {to}, keyed by booking {bookingId}")]
    public void ThenOneEmailWasSent(string to, Guid bookingId)
    {
        var sent = Fixture.Emails.SentEmails();
        SpecAssert.Check("emails sent", sent.Count, 1);
        if (sent.Count == 1)
        {
            SpecAssert.Check("to", sent[0].To, to);
            SpecAssert.Check("idempotency key", sent[0].IdempotencyKey, bookingId);
        }
    }

    [Then("the email gateway was given nothing to send")]
    public void ThenNoEmailWasSent() => SpecAssert.Check("emails sent", Fixture.Emails.SentEmails().Count, 0);

    // ---- The clock -------------------------------------------------------------------------------------------

    /// <summary>
    /// Today, in the hotel's time zone (UTC, as the model's examples take it). Freezes Bobcat's controllable clock, as
    /// GivenTheDateIs does, and points the application's TimeProvider at it: see <see cref="SpecClock"/>.
    /// </summary>
    [Given("today is {date}")]
    public void GivenToday(DateOnly date) => freeze(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));

    /// <summary>Now, to the minute, for the decisions that compare times rather than dates.</summary>
    [Given("it is {now}")]
    public void GivenNow(DateTimeOffset now) => freeze(now);

    private void freeze(DateTimeOffset now)
    {
        var clock = BobcatClock.Controllable();
        clock.SetUtcNow(now);
        Fixture.Clock.Follow(clock);
    }

    // ---- Messages the act caused --------------------------------------------------------------------------------

    [Then("Roll Availability was issued for rooms {rooms} and no others")]
    public void ThenRollsWereIssuedFor(params int[] rooms)
    {
        var issued = TheMessagesSent.OfType<RollAvailability>().Select(x => x.RoomNumber).Order().ToArray();
        SpecAssert.Check("rooms rolled", string.Join(", ", issued), string.Join(", ", rooms.Order()));
    }

    // ---- What the act caused, cascades included -------------------------------------------------------------

    /// <summary>
    /// The model's "then" with nothing under it: no event was appended by the act or by anything it caused. ThenNoEvents
    /// judges only the act's own events, and an automation's events come through a cascade.
    /// </summary>
    [Then("nothing is appended")]
    public void ThenNothingIsAppended()
        => SpecAssert.Check("events appended", LastAct?.AllNewEvents.Count ?? 0, 0);
}
