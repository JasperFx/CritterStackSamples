using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace ShoppingCart.Items;

/// <summary>The customer presses "Clear" (Understanding Eventsourcing, p.216)</summary>
public record ClearCart(Guid CartId);

/// <summary>Every item left the cart</summary>
public record CartCleared(Guid CartId);

/// <summary>Clears the cart. Clearing has no rules, and clearing an empty cart is accepted, at least for now (p.350)</summary>
public static class ClearCartEndpoint
{
    [WolverinePost("/api/clear-cart")]
    [EmptyResponse]
    public static CartCleared Post(ClearCart command, [WriteModel] Cart cart) => new(command.CartId);
}
