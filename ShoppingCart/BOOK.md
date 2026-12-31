# The sample and the book

How this sample lines up with Martin Dilger's *Understanding Eventsourcing* (2024): where each slice is in the book,
where it is in Dilger's Kotlin code, and where the sample's model differs from the book's. Page numbers are the book's
printed pages. Part II (ch. 11 to 18) models the cart on a board, and Part III (ch. 19 to 28) implements it with Kotlin,
Spring and Axon. The code is at [dilgerma/eventsourcing-book](https://github.com/dilgerma/eventsourcing-book), one
branch per step.

## Slice map

| Slice in the sample | Chapter | Pattern | Book: model | Book: code | Dilger's branch |
|---|---|---|---|---|---|
| [AddItem](ShoppingCart/Items/AddItem.cs) | Items | state change | ch. 12 (p.188), ch. 13 (p.204-214), stock check ch. 16 (p.252) | ch. 21 (p.302) | [`02/slice-add-item`](https://github.com/dilgerma/eventsourcing-book/tree/02/slice-add-item) |
| [CartItems](ShoppingCart/Items/CartItems.cs), view and query | Items | state view | ch. 12 (p.186, p.192), ch. 13 (p.211-212) | ch. 22 (p.327) | [`03/live-report-read-modell`](https://github.com/dilgerma/eventsourcing-book/tree/03/live-report-read-modell) |
| [RemoveItem](ShoppingCart/Items/RemoveItem.cs) | Items | state change | ch. 12 (p.195) | ch. 23 (p.341-345) | [`04/remove-item`](https://github.com/dilgerma/eventsourcing-book/tree/04/remove-item) |
| [ClearCart](ShoppingCart/Items/ClearCart.cs) | Items | state change | ch. 14 (p.216) | ch. 23 (p.350) | [`05/clear-cart`](https://github.com/dilgerma/eventsourcing-book/tree/05/clear-cart) |
| [ExternalInventoryChanged](ShoppingCart/Inventory/ExternalInventoryChanged.cs) | Inventory | translation | ch. 16 (p.242-245) | ch. 24 (p.354-364) | [`06/inventory-translation`](https://github.com/dilgerma/eventsourcing-book/tree/06/inventory-translation) |
| [Inventories](ShoppingCart/Inventory/Inventories.cs), view and query | Inventory | state view | ch. 16 (p.247-249) | ch. 25 (p.367-380) | [`07/inventories-database-projection`](https://github.com/dilgerma/eventsourcing-book/tree/07/inventories-database-projection) |
| [ExternalPriceChanged](ShoppingCart/PriceChange/ExternalPriceChanged.cs) | Price Change | translation | ch. 17 (p.256-258) | ch. 26 (p.384-393) | [`08/price-change-translation`](https://github.com/dilgerma/eventsourcing-book/tree/08/price-change-translation) |
| [CartsWithProducts](ShoppingCart/PriceChange/CartsWithProducts.cs) | Price Change | state view (to-do list) | ch. 17 (p.261-263) | ch. 26 (p.395-404) | [`09/carts-with-products`](https://github.com/dilgerma/eventsourcing-book/tree/09/carts-with-products) |
| [ArchiveItem](ShoppingCart/PriceChange/ArchiveItem.cs) | Price Change | automation | ch. 17 (p.263-265) | ch. 26 (p.405-413) | [`10/archive-item`](https://github.com/dilgerma/eventsourcing-book/tree/10/archive-item) |
| [SubmitCart](ShoppingCart/Submission/SubmitCart.cs) | Submission | state change | ch. 15 (p.226-231), stock check ch. 16 (p.253) | ch. 27 (p.421-426) | [`11/submit-cart`](https://github.com/dilgerma/eventsourcing-book/tree/11/submit-cart) |
| [SubmittedCartData](ShoppingCart/Submission/SubmittedCartData.cs) | Submission | state view (to-do list) | ch. 15 (p.233) | ch. 27 (not in the code, see below) | |
| [PublishCart](ShoppingCart/Submission/PublishCart.cs) | Submission | automation, outbound | ch. 15 (p.232-240) | ch. 27 (p.427-441) | [`12/publish-cart`](https://github.com/dilgerma/eventsourcing-book/tree/12/publish-cart) |

Each slice's specifications are in [ShoppingCart.Specs](ShoppingCart.Specs/), in the folder of its chapter.
[MODELING.md](MODELING.md) has the rules and examples of each slice with their pages.

These parts of the book are not in the sample:

- ch. 28, breaking changes, upcasting and replays (branches `13/breaking-changes` and `13/breaking-changes-replay`);
- ch. 26's second processor, which subscribes to the read model's updates to close the race described below
  (branch `10/archive-item-with-subscribing-read-modell`);
- ch. 27's dead letter queue variant (branch `12/publish-cart-dlq`);
- Part IV's patterns and Part V's topics, which the book builds as separate small applications (the `pattern/*` and
  `missing-chapters-*` branches).

## Which model of the book

The book's cart exists in three forms. They mostly agree, but not completely.

| | Slices | Translations | Automations | Notes |
|---|---|---|---|---|
| The figures in Part II (ch. 11 to 18) | 16 | Inventory and Price, each issuing a Change command | Archive Items, Publish Cart | the version the text explains |
| `config.json` in the book's repository, the board as an eventmodelers export | 13 | none: Change Inventory and Change Price are state changes | none: Archive Item and Publish Cart are state changes | adds a view Changed Prices, fed by Price Changed and read by the archive processor |
| the cart demo board on eventmodelers.ai | 16 | none: Change Inventory and Change Price are automations | Archive Item, Publish Cart | Changed Prices again; three events drawn as slices of their own |

The sample follows the book's text and figures. Where the text, the figures and the code disagree, MODELING.md says
which one it took, case by case. Neither board file is used or copied: the repository has no licence, and the demo
board's licence (CC BY-NC 4.0) doesn't fit this repository's MIT licence.

The sample has 14 declared slices in four chapters, Items, Inventory, Price Change and Submission, in the domain Cart.
That is the book's grouping: its text names the four sub-chapters (p.270), and its figure on p.275 shows the same four,
with Submit Cart for Submission.

## Where the sample differs from the book

### Each translation is one slice

On the board, the Inventory Translation issues a Change Inventory command, and the Price Translation issues Change
Price. The book's code then skips the decision: the listener records the event, with "no need for validation", and the
aggregate could have been left out altogether (p.358-364). The sample's model says the same thing in one slice each: the
outside message comes in, and the internal event goes out. That is how the 16 slices of the figures become the
sample's 14.

### One stream per product, not two

The book keeps two streams per product, both keyed by the product's id: Inventory and Pricing, two swimlanes (p.358,
p.389). Marten's stream ids are unique across stream types, so two streams can't share the product's id. Neither
translation decides anything, so both record into one stream per product, [Product](ShoppingCart/Product.cs). The
book calls its own name for that stream provisional (p.367).

### The outside messages are their own types

The board gives the outside message and the internal event the same name, Inventory Changed, and Price Changed. The
book's code calls the outside ones `External…` (p.245, p.363), and so does the sample. The internal event never
leaves the application. The outside message never goes into the event store.

### Automations: a processor and its command

The board draws each automation as a processor that issues a command, and the command as the next slice. The sample
declares each automation and its command as one slice (`model.Automation(nameof(ArchiveItem))`), as the JasperFx
model does.

In the code each automation is two handlers, each in a class of its own. One hears the trigger event and issues the
command (`PriceChangedHandler`, `CartSubmittedHandler`). The other is the cart deciding on the command
(`ArchiveItemHandler`, `PublishCartHandler`). The declared automation claims the trigger's handler as one of its entry
points, so `describe-event-model` shows each automation as one slice.

The board in the repository also has a view Changed Prices that the archive processor reads. The book's text never
discusses it, and the sample has no such view: the processor hears Price Changed itself and looks the carts up in
Carts with Products (p.263-264, p.405-406).

### How the processors hear the events

The book's processors are Axon event handlers (p.405, p.433). The sample's hear the events through Marten's event
forwarding: when a handler records Price Changed or Cart Submitted, the same transaction sends the event to Wolverine
through the outbox (`UseFastEventForwarding` in [Program.cs](ShoppingCart/Program.cs)). That changes two of the
issues the book raises for its processors (p.411-412):

- a replay doesn't run the processors again, because forwarding happens when an event is recorded, not when a
  projection reads it;
- each Archive Item is its own message, so a failure in one cart doesn't touch the other carts. What the business
  wants done with a cart that failed is still a question on the model.

The third issue stays open. Carts with Products is updated after the events are recorded, so a price change right after
an item was added can miss that cart (p.404, p.411). The book discusses it with the experts and closes it in a second
branch. The sample keeps it as a question on the model.

### The views' lifecycles

| View | Book | Sample |
|---|---|---|
| Cart Items | a live report, folded from the cart's events on every read (ch. 22, p.328, p.336-337) | `LiveStreamAggregation<CartItems>` |
| Inventories | a database projection, updated after the events are recorded (ch. 25, p.367-373) | an async snapshot |
| Carts with Products | a database projection (ch. 26, p.395-404) | an async snapshot |
| Submitted Cart Data | a read model on the board (p.233). The code has none: its publisher reacts to Cart Submitted and reads the cart (p.433) | an inline snapshot, written in the transaction that records Cart Submitted, so it is there when the publisher reads it |

### Publishing the cart

The book weighs a transactional outbox (p.429-430) against Kafka transactions (p.431-432) and chooses Kafka
transactions tied to the database transaction (p.435-437). The sample uses Wolverine's durable outbox: the cart sends
External Cart Published only once Cart Published is recorded, and keeps retrying the send until Kafka takes it. A cart
is published once: a Publish Cart delivered again after the cart went out records nothing and sends nothing. A Publish
Cart for a cart that was not submitted is not published, and is recorded as Cart Publication Failed for the business to
follow up, the shape the book ends with (p.438-441). The book also records that failure when the order system cannot
take the cart; the sample leaves that to the outbox's retries. The dead letter queue variant the book shows first is
not in the sample.

The topics are the book's: `inventories` (p.364), `price_changes` (p.392) and `published_carts` (p.435). The records
are plain JSON with camel-cased names, as in the book (p.361-362, p.432-433).

### The stock checks

The model in ch. 16 refuses to add an item that is out of stock (p.252), and refuses to submit a cart that holds one
(p.253). The book's code doesn't show either check (ch. 21, ch. 27). The sample has both:
[AddItem](ShoppingCart/Items/AddItem.cs) and [SubmitCart](ShoppingCart/Submission/SubmitCart.cs) read the product's
entry in Inventories, which the book accepts as lagging behind (p.376-377). A product the inventory system never
reported is not refused: the book doesn't say what to do with one, so that is a question on the model.

### Submit Cart carries only the cart

On the board, Submit Cart carries the ordered products (p.228). The book's code keeps the command to the cart's id,
because the products and prices are already in the cart's events (p.423), and so does the sample.

### Routes

The commands and queries are HTTP endpoints at the routes Wolverine's scaffold writes for them: `POST /api/add-item`,
`POST /api/remove-item`, `POST /api/clear-cart`, `POST /api/submit-cart`, `GET /api/carts/{cartId}` and
`GET /api/inventories/{productId}`. They are not the routes of the book's code.

## What the book leaves open

The model carries 19 open questions, each one a point the book doesn't settle. Some examples: whether three items means
three lines or three units, where an item's price comes from, whether a price decrease also takes the product out of the
carts, and whether a submitted cart is still listed for a price change. The slices are built the way the book's code behaves, and each question stays on its slice.
MODELING.md gives each question with its pages, and `dotnet run -- describe-event-model --hotspots-only` lists them.
