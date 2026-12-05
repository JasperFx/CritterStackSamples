using Marten;
using Wolverine.Attributes;
using Wolverine.Http;
using Wolverine.Persistence;

namespace WebApiWithMarten;

// The way we'd write it today: a Wolverine.Http endpoint that returns the new document and the
// event, and lets Wolverine's Marten transactional middleware commit both through the outbox
public static class OrderEndpoints
{
    [Transactional]
    [WolverinePost("/orders")]
    public static (CreationResponse<Guid>, OrderCreated, IStorageAction<Order>) Post(CreateOrder command)
    {
        var order = new Order { Id = Guid.CreateVersion7(), Description = command.Description };

        return (
            new CreationResponse<Guid>($"/orders/{order.Id}", order.Id),
            new OrderCreated(order.Id),
            Storage.Insert(order));
    }

    [WolverineGet("/orders")]
    public static Task<IReadOnlyList<Order>> GetAll(IQuerySession session)
        => session.Query<Order>().ToListAsync();

    [WolverineGet("/orders/{id}")]
    public static Order Get([Entity] Order order) => order;
}
