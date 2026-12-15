using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace ShoppingCart.Items;

/// <summary>The customer presses the minus button on a cart line (Understanding Eventsourcing, p.195)</summary>
public record RemoveItem(Guid CartId, Guid ItemId);

/// <summary>An item left the cart because the customer removed it</summary>
public record ItemRemoved(Guid CartId, Guid ItemId);

/// <summary>Removes an item from the cart</summary>
public static class RemoveItemEndpoint
{
    public static ProblemDetails Validate(RemoveItem command, Cart cart)
    {
        // The experts decided that removing an item that is not there is an error, not something to ignore (p.345)
        if (cart.Items.All(x => x.ItemId != command.ItemId))
            return new ProblemDetails { Detail = "The item is not in the cart", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/remove-item")]
    [EmptyResponse]
    public static ItemRemoved Post(RemoveItem command, [WriteModel] Cart cart) => new(command.CartId, command.ItemId);
}
