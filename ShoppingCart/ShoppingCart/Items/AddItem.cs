using Microsoft.AspNetCore.Mvc;
using ShoppingCart.Inventory;
using Wolverine.Http;
using Wolverine.Persistence;
using Wolverine.Persistence.EventSourcing;

namespace ShoppingCart.Items;

// The Items chapter: a customer adds items to a cart session, removes them, or clears the cart.
// Names follow the book's board. "aggregateId" became CartId, the name the book offers for it (p.218-219).

/// <summary>The customer adds an item to the cart (Understanding Eventsourcing, p.188 and p.306)</summary>
public record AddItem(Guid CartId, string Description, string Image, decimal Price, Guid ItemId, Guid ProductId);

/// <summary>A cart session started: it starts with its first item (p.259-261)</summary>
public record CartCreated(Guid CartId);

/// <summary>An item is in the cart</summary>
public record ItemAdded(Guid CartId, string Description, string Image, decimal Price, Guid ItemId, Guid ProductId);

/// <summary>Adds an item to the cart, and starts the cart session when there is none yet</summary>
public static class AddItemEndpoint
{
    public static ProblemDetails Validate(
        AddItem command,
        Cart? cart,
        [Entity(nameof(AddItem.ProductId), Required = false)] Inventories? inventories)
    {
        // The limit comes from the fulfillment system, and nobody knew why (p.209)
        if (cart is { Items.Count: >= 3 })
            return new ProblemDetails { Detail = "The cart already holds three items", Status = 400 };

        // A product the inventory system never reported is not known to be out of stock (an open question)
        if (inventories is { Inventory: <= 0 })
            return new ProblemDetails { Detail = "The product is out of stock", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/add-item")]
    [EmptyResponse]
    public static EventsToAppend Post(AddItem command, [WriteModel] Cart? cart)
    {
        var events = new EventsToAppend();
        if (cart is null) events.Add(new CartCreated(command.CartId));

        events.Add(new ItemAdded(command.CartId, command.Description, command.Image, command.Price, command.ItemId, command.ProductId));
        return events;
    }
}
