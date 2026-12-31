# The modeling conversation

This is the record of the conversation that produced the Event Model in
[`ShoppingCart/*/…Model.cs`](ShoppingCart/). It follows the JasperFx AI skill
`critterstack-sdd-event-model-from-conversation`: the story as events, what causes each event, what people need
to see, Example Mapping per slice, and what each command decides against.

**The stakeholder is the book.** Martin Dilger's *Understanding Eventsourcing* (2024) models this cart on a board in
Part II (ch. 11 to 18) and implements it in Kotlin, Spring and Axon in Part III (ch. 19 to 28). The modeler asked
the questions below; every answer comes from the book, paraphrased, with its page (*p.* is the printed page). Where
the book's text, figures and code disagree, the answer says so. Where the book says nothing, the answer is "the book
doesn't say", and the model carries a `.Question(…)`: the skill's first ground rule is never to invent a rule, a
number or a state.

## Pass 1: the story, as events

**Walk me through it from the start. What is the first thing that happens?**
A customer of a coffee shop adds an item to a cart (p.179). Before that, nothing in this model: the product
catalogue is outside it, and the products are assumed to be there (p.185).

**When does a cart begin?**
Nobody had a strong opinion, so a cart session starts with its first item: Cart Created, then Item Added (p.259-261).

**And then?**
The customer can remove an item (Item Removed) or clear the whole cart (Cart Cleared), at any time (p.187, p.216).

**How does it end?**
The customer orders the cart: Cart Submitted (p.226). The submitted cart then goes to the order system, which runs
order processing, payment and fulfillment (p.232). Recording that it went out is Cart Published, and a publication
that went wrong is Cart Publication Failed (ch. 27, p.434-441).

**Are there other ways the cart changes?**
Two outside systems report into it (p.178-179):
- the inventory system reports how many of a product are in stock: Inventory Changed (ch. 16);
- the pricing system reports a price change: Price Changed (ch. 17). The product then leaves every cart that holds
  it, because a wrong price must never reach an order: Item Archived (p.256-257, p.265).

**What else came up in the brainstorm?**
Item upgraded, Item downgraded, Voucher Applied and Customer Notified (p.179-182). The book never models them. They are
left out here too, and the voucher is a question on the price change.

Events, as the book names them: Cart Created, Item Added, Item Removed, Cart Cleared, Inventory Changed, Price Changed,
Item Archived, Cart Submitted, Cart Published, Cart Publication Failed, plus the outside messages Inventory Changed,
Price Changed and External Cart Published. The book gives the inside and outside events the same names on its board;
its code calls the outside ones `External…` (p.245, p.363). The model follows the code, so the two never share a type.

## Pass 2: what causes each event

| Event | Caused by | Book |
|---|---|---|
| Cart Created, Item Added | the customer adds an item (**Add Item**); Cart Created only when there is no cart yet | p.188, p.214 |
| Item Removed | the customer presses the minus button on a cart line (**Remove Item**) | p.195 |
| Cart Cleared | the customer presses "Clear" (**Clear Cart**) | p.216 |
| Cart Submitted | the customer presses "Order now" (**Submit Cart**) | p.226 |
| Inventory Changed | the inventory system, through the Inventory Translator | p.245 |
| Price Changed | the pricing system, through the Price Change Translator | p.258 |
| Item Archived | a processor that reacts to Price Changed and issues **Archive Item**, one per affected cart | p.263-264, p.405 |
| Cart Published, Cart Publication Failed | a processor that reacts to Cart Submitted and issues **Publish Cart** | p.234-238, p.433 |

**What does the customer supply when adding an item?**
The cart, a description, an image, a price, an item id and the product id (p.306). The product id was added in
ch. 16, so the inventory can be matched to an item (p.249). The book's word for the cart's id is "aggregateId", and
it offers "cart-id" in case that is too technical (p.218-219); the model says `CartId`.

**And when ordering?**
Only which cart. The book's board gives Submit Cart the ordered products (p.228); its code keeps the command to the
cart's id, because the products and prices are already in earlier events (p.423). The model follows the code.

**The translators issue Change Inventory and Change Price commands on the board. Is there any decision in them?**
No. There is "very few logic involved, so there is no need for validation"; the listener issues the command
directly, and the aggregate could have been left out altogether (p.358-364). So each translation is one slice: the
outside message in, the internal event out.

## Pass 3: what people need to see

**What does the customer look at when deciding?**
The cart screen: one line per item with its image, description and price, the total, an indicator of how many are in
stock, a minus button per line, "Clear" and "Order now" (p.186, p.247). The total is the sum of the items' prices and
exists only on the screen (p.192). That is **Cart Items**, read with a query when the customer opens the cart.

**Where does the stock indicator come from?**
From **Inventories**: one entry per product with its inventory, e.g. product 4711 has 17 in stock (p.247-249). The
screen asks for it per product (p.380).

**Who else needs to know what happened?**
- The price-change processor needs to find every cart that holds a product: **Carts with Products**, built for that
  use only, not as a general list of active carts (p.261-262).
- The order system needs the whole submitted cart, not the cart's low-level events (p.232). On the board a read model,
  **Submitted Cart Data**, feeds the publishing processor (p.233); the code reacts to Cart Submitted directly (p.433).
  The model keeps the board's read model.

## Pass 4: rules, refusals and examples

### Add Item
- *When can it not be done?* When the cart already holds three items. The rule comes from the fulfillment system, and
  nobody knew why (p.209). And when the product is out of stock (p.243).
- *Must always be true afterwards?* A cart never holds more than three items. A cart session starts with its first item.
- Examples:
  - nothing yet → Add Item → Cart Created, then Item Added (p.214, p.260);
  - three items added → Add Item → refused (p.210, p.317);
  - the product's inventory is 0 → Add Item for it → refused (p.252).
- Open: whether three items means three lines or three units (the screen has a quantity selector, no event carries a
  quantity, p.186); adding the same product twice; where the price comes from; a product the inventory system never
  reported; adding to a submitted cart. The book says nothing on any of these.

### Remove Item
- *When can it not be done?* When the item is not, or no longer, in the cart. The experts decided that this is an
  error, not something to ignore (p.345).
- Examples: an item added → Remove Item → Item Removed (p.343); an item added and removed → Remove Item → refused (p.345).
- Open: removing from a submitted cart.

### Clear Cart
- *When can it not be done?* Never: clearing has no rules, and clearing an empty cart is accepted, at least for now (p.350).
- Example: an item added → Clear Cart → Cart Cleared (p.223).
- Open: clearing a cart that never had an item, or one that was submitted.

### Cart Items
- The total is the sum of the prices of the items in the cart (p.192). An item that was removed, cleared or archived
  is no longer shown (p.211, p.225, p.266). An item that goes out of stock stays in the cart (p.243, p.251).
- Examples (Given / Then):
  - an item at 5 → one item, total 5 (p.212);
  - an item added and removed → no items, total 0 (p.212);
  - an item at 9.99, then the cart cleared → no items (p.225);
  - an item added, then its product's inventory changes to 0 → the item is still there (p.251).
- Open: how the customer is told that the cart holds an item that is out of stock. Only a hint on the screen is drawn
  (p.250).

### Inventory (the translation and Inventories)
- The inventory system's report is recorded as it is, without checks (p.358-364). It carries the current inventory of
  a product, not a change, so a product's latest report replaces the one before (p.358, p.372).
- Examples: the inventory system reports product P at 17 → Inventory Changed for P at 17 (p.364); Inventory Changed
  for P at 0 → Inventories shows P at 0 (p.252).
- The experts accept a stock figure that lags, because every order is reviewed later anyway (p.376-377).
- Open: whether "out of stock" means zero or below a threshold. Ch. 15 announces a threshold (p.241); ch. 16 only
  uses zero.

### Price Change (the translation, Carts with Products and Archive Item)
- The pricing system's report is recorded as it is (p.388-392). It carries the old and the new price (p.257).
- A cart is listed for a product while it holds an item of that product: listed by Item Added, unlisted by Item
  Removed, Item Archived and Cart Cleared (p.262-263, p.395-401).
- When a product's price changes, it leaves every cart that holds it (p.256-257). The processor issues one Archive
  Item per cart; the cart decides which of its items holds the product and records Item Archived (p.405-410). An item
  that already left the cart is left alone, with no event and no error (p.410).
- Examples:
  - the pricing system reports product P from 25.99 to 26.99 → Price Changed (p.393);
  - a cart with an item of P → Carts with Products lists the cart for P (p.402);
  - a cart with an item of P, then P's price goes from 9.90 to 10.90 → Item Archived (p.256, p.406);
  - an item of P added and removed → Archive Item for P → nothing (p.410).
- Open: a price decrease or an unchanged price; carts that were already submitted; what happens when archiving fails
  for some carts (p.412-413); a price change that misses a cart because it came right after the item was added
  (p.404, p.411); telling the customer, and Marketing's voucher at the old price (p.265, backlog).

### Submit Cart
- *When can it not be done?* When the cart is empty: an empty cart is never submitted (p.230). When it was already
  submitted (the code, p.425-426; the board never models it). When it holds an item that is out of stock (p.243,
  p.253).
- The total is the sum of the item prices when the cart is submitted (p.229). The three-item limit is not checked
  again: rules are checked when an item is written (p.231).
- Examples:
  - an item added → Submit Cart → Cart Submitted with the item's product and price and the total (p.229);
  - no items → Submit Cart → refused (p.230);
  - submitted once → Submit Cart → refused (p.425);
  - an item of P added, then P's inventory goes to 0 → Submit Cart → refused (p.253).
- Open: recording a refused submission as an event (Cart Submission Failed, suggested and not adopted, p.254);
  giving up after three failed submissions (a possible rule, p.273).

### Submitted Cart Data and Publish Cart
- The order system receives the whole cart (p.232). A cart that was not submitted is not published, and the failure
  is recorded (p.441). The business chose to record failures, not to park them in a dead letter queue, because they
  want to help the customer at once (p.438-440).
- Examples:
  - an item added and the cart submitted → Submitted Cart Data holds the cart (p.233);
  - an item added and the cart submitted → Publish Cart → External Cart Published to the order system and Cart
    Published (p.238-240, p.434);
  - an item added, the cart not submitted → Publish Cart → Cart Publication Failed (p.441).
- Decided for the sample: a cart is published only once, and a second Publish Cart changes nothing. The book's code
  refuses a second publication (p.437); here a second Publish Cart is what a redelivered message looks like, so it is
  quietly ignored rather than recorded as a failure.
- Open: who resolves a failed publication, and how (a screen for business people is mentioned, never drawn, p.440); when a
  cart leaves Submitted Cart Data (two figures draw an arrow from the published cart to it, p.422, p.427, and the
  text never explains it).

## Pass 5: what each command decides against

**Is each of these about one existing cart?**
Yes. One cart session is one stream, keyed by the cart's id (p.306, p.408). Add Item also starts it when there is
none, so it decides against the cart rather than always starting one. Remove Item, Clear Cart, Archive Item, Submit
Cart and Publish Cart decide against one cart.

**Does any decision look across several carts?**
No. The price-change processor looks across carts, but it only finds them; each cart decides for itself (p.405-410).

**And the inventory and the prices?**
The book keeps one stream per product for the inventory, and another per product for the price: the swimlanes
Inventory and Pricing (p.358, p.389). Swimlanes are stream boundaries (p.122). The author isn't sure what "Inventory"
means and keeps it provisional (p.367).

*After the session, when building it:* Marten keeps stream ids unique across stream types, so two streams per product
that are both keyed by the product's id are not possible. Neither translation decides anything, so both record into one
stream per product, `Product`, keyed by the product's id ([Product.cs](ShoppingCart/Product.cs)).

**Add Item and Submit Cart check the stock. Is that part of the cart's decision?**
The model says so (p.252-253). The decision reads Inventories, which the book accepts as lagging (p.376). The book's
code never shows the check (ch. 21, ch. 27).

## Ending the session

1. **The model**, as `dotnet run -- describe-event-model` prints it: 14 slices in four chapters, Items, Inventory,
   Price Change and Submission, in the domain Cart. The book's text calls the chapter Shopping with these four
   sub-chapters (p.270); its figure says Cart with Items, Inventory, Price Change and Submit Cart (p.275).
2. **Open questions**, all for the business, all left open by the book: the 19 `.Question(…)` lines in the model,
   listed by `describe-event-model --hotspots-only`.
3. **Left out on purpose**: upgrading and downgrading items, vouchers, notifying the customer (ch. 11, never modeled
   by the book); the error flows "Submit Cart Error" and "Submit Cart Abort" (ch. 18), which the book sketches as a
   separate model.
4. **Ready to build**: every slice has at least one example. The slices with open questions are built the way the
   book's code behaves, and the question stays on the slice.
