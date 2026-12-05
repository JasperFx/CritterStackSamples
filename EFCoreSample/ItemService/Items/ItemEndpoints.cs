using Wolverine.Http;
using Wolverine.Persistence;

namespace ItemService.Items;

// How you'd write it today: a Wolverine.HTTP endpoint as a pure function. No DbContext, no
// SaveChangesAsync(), no IMessageBus. The returned IStorageAction and the cascaded message
// are committed together by the EF Core transactional middleware
public static class ItemEndpoints
{
    [WolverinePost("/items")]
    public static (CreationResponse<Guid>, IStorageAction<Item>, ItemCreated) Post(CreateItemCommand command)
    {
        var item = new Item { Id = Guid.CreateVersion7(), Name = command.Name };

        return (
            new CreationResponse<Guid>($"/items/{item.Id}", item.Id),
            Storage.Insert(item),
            new ItemCreated(item.Id));
    }

    // [Entity] loads the Item by the id route argument, and a missing Item is a 404
    [WolverineGet("/items/{id}")]
    public static Item Get([Entity] Item item) => item;

}
