using JasperFx.Events.EventModeling;
using ShoppingCart.Inventory;
using ShoppingCart.Items;

namespace ShoppingCart.Submission;

/// <summary>
/// The Submission chapter of the cart (Understanding Eventsourcing, ch. 15 and 27, with the inventory rule from ch. 16)
/// </summary>
public class SubmissionModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Cart").InChapter("Submission");

        model.Command<SubmitCart>()
            .Actor("Customer").FromScreen("Cart")
            .TriggeredBy("Order now", TriggerKind.Human)
            .Against<Cart>()
            .Reads<Inventories>()
            .Emits<CartSubmitted>()
            .Rule("An empty cart cannot be submitted")
            .Refuses("The cart is empty")
            .Rule("A cart is submitted only once")
            .Refuses("The cart was already submitted")
            .Rule("A cart with an item that is out of stock cannot be submitted")
            .Refuses("The cart holds an item that is out of stock")
            .Rule("The total is the sum of the item prices when the cart is submitted")
            .Question("Should a refused submission be recorded as an event (Cart Submission Failed, suggested in ch. 16) instead of an error?")
            .Question("Is the cart given up after three failed submissions? (a possible rule, ch. 18)");

        // The cart knows its items and their prices; the total is summed when the cart is submitted (ch. 15)
        model.Shape<CartSubmitted>()
            .Field("OrderedProducts").Many().From<Cart>(x => x.Items)
            .Field("TotalPrice").From<Cart>(x => x.Items);

        model.View<SubmittedCartData>()
            .From<CartSubmitted>()
            .Question("When does a cart leave the submitted cart data? Two figures in ch. 27 draw an arrow from the published cart to it that the text never explains");

        model.Automation(nameof(PublishCart))
            .Actor("Bot")
            .TriggeredBy("A cart was submitted", TriggerKind.MessageHandler)
            .On<CartSubmitted>()
            .Reads<SubmittedCartData>()
            .Command<PublishCart>()
            .Against<Cart>()
            .Emits<CartPublished>()
            .Emits<CartPublicationFailed>()
            .Publishes<ExternalCartPublished>()
            .ExternalSystem("Order system", ExternalSystemDirection.Outbound)
            .Rule("The order system receives the whole cart, not the cart's events")
            .Rule("A cart that was not submitted is not published, and the failure is recorded for the business to follow up")
            .Rule("A cart is published only once")
            .Question("Who resolves a failed publication, and how? Ch. 27 mentions a screen for business people that is never drawn");

        // The order system must get every published cart: External Cart Published commits with Cart Published through
        // the durable outbox (Program.cs), and a redelivery is harmless because the cart publishes itself only once
        model.Message<ExternalCartPublished>().Delivery(DeliveryGuarantee.AtLeastOnce);
    }
}
