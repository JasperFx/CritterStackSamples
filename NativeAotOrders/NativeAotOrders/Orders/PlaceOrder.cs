using Wolverine.Http;
using Wolverine.Marten;

namespace NativeAotOrders.Orders;

public record PlaceOrder(string Customer, decimal Total);

public static class PlaceOrderEndpoint
{
    public static IEnumerable<string> Validate(PlaceOrder command)
    {
        if (string.IsNullOrWhiteSpace(command.Customer)) yield return "Customer is required";
        if (command.Total <= 0) yield return "Total must be more than zero";
    }

    [WolverinePost("/orders")]
    public static (CreationResponse<Guid>, IStartStream) Post(PlaceOrder command)
    {
        var id = Guid.CreateVersion7();
        return (
            new CreationResponse<Guid>($"/orders/{id}", id),
            MartenOps.StartStream<Order>(id, new OrderPlaced(id, command.Customer, command.Total)));
    }
}
