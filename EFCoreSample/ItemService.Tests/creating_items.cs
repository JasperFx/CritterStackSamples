using Alba;
using ItemService.Items;
using Wolverine.EntityFrameworkCore;
using Wolverine.Http;
using Wolverine.Tracking;

namespace ItemService.Tests;

public class creating_items(AppFixture fixture) : ItemServiceContext(fixture)
{
    [Fact]
    public async Task through_the_message_handler()
    {
        var tracked = await Host.InvokeMessageAndWaitAsync(new CreateItemCommand("Through the handler"));

        // The cascaded message went out through the outbox and was handled
        var created = tracked.Executed.SingleMessage<ItemCreated>();
        (await Load<ItemsDbContext, Item>(created.Id))!.Name.ShouldBe("Through the handler");
    }

    [Fact]
    public async Task through_the_handler_with_a_dbcontext_not_integrated_with_wolverine()
    {
        var tracked = await Host.InvokeMessageAndWaitAsync(new CreateItemWithDbContextNotIntegratedWithOutbox("Plain DbContext"));

        var created = tracked.Executed.SingleMessage<ItemCreated>();
        (await Load<ItemsDbContextWithoutOutbox, Item>(created.Id))!.Name.ShouldBe("Plain DbContext");
    }

    [Fact]
    public async Task through_the_wolverine_http_endpoint()
    {
        IScenarioResult result = null!;
        var tracked = await Host.ExecuteAndWaitAsync(async () =>
        {
            result = await Host.Scenario(x =>
            {
                x.Post.Json(new CreateItemCommand("Through HTTP")).ToUrl("/items");
                x.StatusCodeShouldBe(201);
            });
        });

        var id = (await result.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;
        tracked.Executed.SingleMessage<ItemCreated>().Id.ShouldBe(id);

        // And read it back through [Entity]
        var item = await Host.GetAsJson<Item>($"/items/{id}");
        item!.Name.ShouldBe("Through HTTP");
    }

    [Fact]
    public async Task a_missing_item_is_a_404()
    {
        await Host.Scenario(x =>
        {
            x.Get.Url($"/items/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
    }

    [Theory]
    [InlineData("/items/create2")] // IDbContextOutbox<ItemsDbContext>
    [InlineData("/items/create3")] // IDbContextOutbox, enrolled by hand
    public async Task through_the_mvc_controller_and_the_dbcontext_outbox(string url)
    {
        var tracked = await Host.ExecuteAndWaitAsync(async () =>
        {
            await Host.Scenario(x =>
            {
                x.Post.Json(new CreateItemCommand("Through MVC")).ToUrl(url);
                x.StatusCodeShouldBeOk();
            });
        });

        var created = tracked.Executed.SingleMessage<ItemCreated>();
        (await Load<ItemsDbContext, Item>(created.Id))!.Name.ShouldBe("Through MVC");
    }

    [Fact]
    public async Task resetting_the_data_reapplies_the_initial_data()
    {
        await Host.InvokeMessageAndWaitAsync(new CreateItemCommand("Wiped out by the reset"));

        // Deletes every row in ItemsDbContext's tables, then runs SeedSampleItems
        await Host.ResetAllDataAsync<ItemsDbContext>(TestContext.Current.CancellationToken);

        foreach (var seeded in SeedSampleItems.Items)
        {
            (await Load<ItemsDbContext, Item>(seeded.Id))!.Name.ShouldBe(seeded.Name);
        }
    }
}
