using Alba;
using InMemoryMediator.Items;
using JasperFx.Core;
using Wolverine;
using Wolverine.Http;
using Wolverine.Tracking;

namespace InMemoryMediator.Tests;

[Collection(nameof(AppCollection))]
public class ItemTests(AppFixture fixture)
{
    private IAlbaHost Host => fixture.Host;

    // Post to a url, and wait for everything Wolverine does because of it
    private async Task<(ITrackedSession, IScenarioResult)> post(string url, object body, int status = 200)
    {
        IScenarioResult result = null!;
        var session = await Host.TrackActivity()
            .Timeout(15.Seconds())
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
            {
                result = await Host.Scenario(x =>
                {
                    x.Post.Json(body).ToUrl(url);
                    x.StatusCodeShouldBe(status);
                });
            }));

        return (session, result);
    }

    private async Task<Item> loadItem(Guid id) => (await Host.GetAsJson<Item>($"/items/{id}"))!;

    [Fact]
    public async Task wolverine_as_mediator()
    {
        var name = $"mediator-{Guid.NewGuid():N}";

        var (session, _) = await post("/items/create", new CreateItemCommand(name));

        // ItemHandler stored the item, and the ItemCreated event went out after the commit
        var created = session.Executed.SingleMessage<ItemCreated>();
        (await loadItem(created.Id)).Name.ShouldBe(name);
    }

    [Fact]
    public async Task wolverine_as_mediator_with_a_response()
    {
        var name = $"response-{Guid.NewGuid():N}";

        var (_, result) = await post("/items/create2", new CreateItemCommand(name));

        // InvokeAsync<ItemCreated>() returned the handler's ItemCreated as the response
        var created = await result.ReadAsJsonAsync<ItemCreated>();
        (await loadItem(created!.Id)).Name.ShouldBe(name);
    }

    [Fact]
    public async Task doing_it_all_myself()
    {
        var name = $"myself-{Guid.NewGuid():N}";

        var (session, _) = await post("/items/create3", new CreateItemCommand(name));

        var created = session.Executed.SingleMessage<ItemCreated>();
        (await loadItem(created.Id)).Name.ShouldBe(name);
    }

    [Fact]
    public async Task the_wolverine_http_way()
    {
        var name = $"http-{Guid.NewGuid():N}";

        var (session, result) = await post("/items", new CreateItemCommand(name), 201);

        var id = (await result.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;
        session.Executed.SingleMessage<ItemCreated>().Id.ShouldBe(id);
        (await loadItem(id)).Name.ShouldBe(name);
    }

    [Fact]
    public async Task an_unknown_item_is_a_404()
    {
        await Host.Scenario(x =>
        {
            x.Get.Url($"/items/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
    }

    // The handler is a pure function, so it needs no database at all
    [Fact]
    public void the_item_handler_creates_an_item_and_says_so()
    {
        var (created, insert) = ItemHandler.Handle(new CreateItemCommand("Shoes"));

        insert.Entity.Name.ShouldBe("Shoes");
        created.Id.ShouldBe(insert.Entity.Id);
    }
}
