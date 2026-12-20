using Marten;
using Microsoft.AspNetCore.Mvc;
using ShoppingCart.Inventory;
using ShoppingCart.Items;
using Wolverine.Http;
using Wolverine.Persistence.EventSourcing;

namespace ShoppingCart.Submission;

// The Submission chapter: the customer orders the cart, and the cart is published to the order system
// (Understanding Eventsourcing, ch. 15 and 27).

/// <summary>
/// The customer presses "Order now". Only the cart's id: the products and prices are already in earlier events (p.423)
/// </summary>
public record SubmitCart(Guid CartId);

/// <summary>The customer ordered the cart</summary>
public record CartSubmitted(Guid CartId, IReadOnlyList<OrderedProduct> OrderedProducts, decimal TotalPrice);

/// <summary>A product in a submitted cart, at the price it had when the cart was submitted</summary>
public record OrderedProduct(Guid ProductId, decimal Price);

/// <summary>Orders the cart</summary>
public static class SubmitCartEndpoint
{
    public static async Task<ProblemDetails> ValidateAsync(SubmitCart command, Cart cart, IQuerySession session, CancellationToken token)
    {
        // "we should not submit an empty cart" (p.230)
        if (cart.Items.Count == 0)
            return new ProblemDetails { Detail = "The cart is empty", Status = 400 };

        // The book's code refuses a second submission (p.425-426); its board never models one
        if (cart.Submitted)
            return new ProblemDetails { Detail = "The cart was already submitted", Status = 400 };

        // The stock as Inventories knows it, which may lag a little (p.253, p.376)
        var inventories = await session.LoadManyAsync<Inventories>(token, cart.Items.Select(x => x.ProductId).Distinct());
        if (inventories.Any(x => x.Inventory <= 0))
            return new ProblemDetails { Detail = "The cart holds an item that is out of stock", Status = 400 };

        return WolverineContinue.NoProblems;
    }

    [WolverinePost("/api/submit-cart")]
    [EmptyResponse]
    public static CartSubmitted Post(SubmitCart command, [WriteModel] Cart cart)
        => new(
            command.CartId,
            cart.Items.Select(x => new OrderedProduct(x.ProductId, x.Price)).ToList(),

            // The three-item limit is not checked again: rules are checked when an item is written (p.231)
            cart.Items.Sum(x => x.Price));
}
