using Microsoft.EntityFrameworkCore;
using Wolverine.Http;
using Wolverine.Persistence;

namespace InMemoryMediator.Items;

// For comparison: the same "create an item" as a Wolverine.Http endpoint, with no mediator
// in between. The endpoint *is* the handler. Plus a way to see what's been stored
public static class ItemEndpoints
{
    [WolverinePost("/items")]
    public static (CreationResponse<Guid>, ItemCreated, Insert<Item>) Post(CreateItemCommand command)
    {
        var item = new Item { Id = Guid.CreateVersion7(), Name = command.Name };
        return (new CreationResponse<Guid>($"/items/{item.Id}", item.Id), new ItemCreated(item.Id), Storage.Insert(item));
    }

    // [Entity] loads the item by the id in the route, and answers 404 if there isn't one
    [WolverineGet("/items/{id}")]
    public static Item Get([Entity] Item item) => item;

    [WolverineGet("/items")]
    public static Task<List<Item>> GetAll(ItemsDbContext db, CancellationToken cancellation)
        => db.Items.OrderBy(x => x.Name).ToListAsync(cancellation);
}
