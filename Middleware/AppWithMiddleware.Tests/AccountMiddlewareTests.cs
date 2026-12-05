using Alba;
using JasperFx.Core;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Http;
using Wolverine.Tracking;

namespace AppWithMiddleware.Tests;

public class AccountMiddlewareTests(AppFixture fixture) : AccountContext(fixture)
{
    [Fact]
    public void the_handlers_are_found_in_the_application_assembly()
    {
        var options = Host.Services.GetRequiredService<WolverineOptions>();
        options.ApplicationAssembly.ShouldBe(typeof(Account).Assembly);
    }

    [Fact]
    public async Task the_middleware_hands_the_account_to_the_credit_handler()
    {
        var account = await OpenAccount(100);

        await Host.InvokeMessageAndWaitAsync(new CreditAccount(account.Id, 50));

        (await LoadAccount(account.Id))!.Balance.ShouldBe(150);
    }

    [Fact]
    public async Task a_debit_lowers_the_balance_and_tells_everybody()
    {
        var account = await OpenAccount(1000);

        var session = await Host.InvokeMessageAndWaitAsync(new DebitAccount(account.Id, 100));

        (await LoadAccount(account.Id))!.Balance.ShouldBe(900);

        // Sent with a "deliver within" rule, so it is thrown away if it's late
        var updated = session.Sent.Envelopes().Single(x => x.Message is AccountUpdated);
        updated.Message.ShouldBe(new AccountUpdated(account.Id, 900));
        updated.DeliverBy.ShouldNotBeNull();
    }

    [Fact]
    public async Task the_middleware_stops_the_handler_when_there_is_no_such_account()
    {
        // Sent from another Wolverine application, the InvalidAccount reply would go back to it.
        // Here the message comes from this application itself
        var session = await Host.SendMessageAndWaitAsync(new DebitAccount(Guid.NewGuid(), 100));

        // DebitAccountHandler never ran, so it sent nothing
        session.Sent.MessagesOf<AccountUpdated>().ShouldBeEmpty();
    }

    [Fact]
    public async Task an_overdrawn_account_gets_a_deadline_in_10_days()
    {
        var account = await OpenAccount(1000, minimumThreshold: 100);

        var session = await Host.InvokeMessageAndWaitAsync(new DebitAccount(account.Id, 1200));

        session.Executed.SingleMessage<AccountOverdrawn>().AccountId.ShouldBe(account.Id);
        session.Scheduled.SingleMessage<EnforceAccountOverdrawnDeadline>().AccountId.ShouldBe(account.Id);
    }

    [Fact]
    public async Task fluent_validation_refuses_a_debit_of_nothing()
    {
        var account = await OpenAccount(1000);

        await Should.ThrowAsync<FluentValidation.ValidationException>(async () =>
            await Host.MessageBus().InvokeAsync(new DebitAccount(account.Id, 0)));

        (await LoadAccount(account.Id))!.Balance.ShouldBe(1000);
    }

    [Fact]
    public async Task open_an_account_and_debit_it_over_http()
    {
        var created = await Host.Scenario(x =>
        {
            x.Post.Json(new OpenAccount(500, 100)).ToUrl("/accounts");
            x.StatusCodeShouldBe(201);
        });
        var id = (await created.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;

        // /accounts/debit only puts the message on a local queue (202 Accepted),
        // so wait for Wolverine to finish handling it
        await Host.ExecuteAndWaitAsync(async () =>
        {
            await Host.Scenario(x =>
            {
                x.Post.Json(new DebitAccount(id, 450)).ToUrl("/accounts/debit");
                x.StatusCodeShouldBe(202);
            });
        }, timeoutInMilliseconds: 10000);

        var account = await Host.GetAsJson<Account>($"/accounts/{id}");
        account!.Balance.ShouldBe(50);
    }

    [Fact]
    public async Task an_unknown_account_is_a_404()
    {
        await Host.Scenario(x =>
        {
            x.Get.Url($"/accounts/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
    }

    // With the account pushed in by the middleware, the handler is a pure function
    [Fact]
    public void credit_account_handler_adds_to_the_balance()
    {
        var account = new Account { Id = Guid.NewGuid(), Balance = 10 };

        var update = CreditAccountHandler.Handle(new CreditAccount(account.Id, 5), account);

        update.Entity.Balance.ShouldBe(15);
    }
}
