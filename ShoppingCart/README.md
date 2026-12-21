# ShoppingCart

The shopping cart from Martin Dilger's book *Understanding Eventsourcing*, built on Wolverine and Marten. A customer
adds items to a cart, removes them or clears the cart, and submits it. An inventory system and a pricing system report
in over Kafka, a price change takes the product out of every cart that holds it, and a submitted cart is published to
an order system over Kafka.

The cart is small (14 slices in four chapters) and still covers all four Event Modeling patterns: state change, state
view, automation and translation. It was modeled and built with the Critter Stack AI skills, following the
spec-driven workflow of Wolverine's [Event Modeling tutorial](https://wolverinefx.net/tutorials/event-modeling):

1. the model came from a conversation, with the book as the stakeholder;
2. pending specifications were scaffolded from it and filled in with the book's examples;
3. the code was written until they passed.

## Packages and versions

| Package | Version |
|---|---|
| WolverineFx.Http.Marten, WolverineFx.Kafka, WolverineFx.RuntimeCompilation, WolverineFx.Bobcat.EventModel | 7.2.0 |
| WolverineFx.Bobcat, WolverineFx.Bobcat.Http | 7.2.0 |
| Marten, Marten.AspNetCore | 10.4.0 |
| Weasel.Postgresql, Weasel.Storage | 10.3.0 |
| JasperFx, JasperFx.Events | 3.33.0 |
| Bobcat, Bobcat.Xunit, Bobcat.Generators, Bobcat.EventModel | 1.5.2 |
| Alba | 9.0.1 |
| xunit.v3 | 4.0.4 |

All set in [Directory.Build.props](Directory.Build.props). Target framework `net10.0`. WolverineFx 7.2.0 brings
slightly older Marten, Weasel and JasperFx, so the application references the newer ones directly.

The Kafka transport in Wolverine 7 runs on the Dekaf client, which needs a Kafka 4.0 or later broker. The repository's
`kafka` service is one.

## Running it

From the repository root, start PostgreSQL and Kafka:

```bash
docker compose up -d
docker compose up -d kafka
```

Then run the application from this folder:

```bash
cd ShoppingCart
dotnet run
```

It listens on http://localhost:5320, creates its `shopping_cart` database on the first start, and subscribes to the
Kafka topics `inventories` and `price_changes`. The topic names are the book's.

Add an item. The first item starts the cart, so make up the ids:

```bash
curl -X POST http://localhost:5320/api/add-item -H "Content-Type: application/json" -d '{
  "cartId": "0199b0a0-0000-7000-8000-000000000001",
  "description": "Cappuccino", "image": "cappuccino.png", "price": 3.20,
  "itemId": "0199b0a0-0000-7000-8000-0000000000a1",
  "productId": "0199b0a0-0000-7000-8000-0000000000b1"
}'

curl http://localhost:5320/api/carts/0199b0a0-0000-7000-8000-000000000001
```

Play the inventory system and report the product at 17 in stock, then ask for it:

```bash
docker compose exec -T kafka kafka-console-producer --bootstrap-server localhost:9092 --topic inventories <<'EOF'
{"productId":"0199b0a0-0000-7000-8000-0000000000b1","inventory":17}
EOF

curl http://localhost:5320/api/inventories/0199b0a0-0000-7000-8000-0000000000b1
```

Submit the cart, and read what the order system receives:

```bash
curl -X POST http://localhost:5320/api/submit-cart -H "Content-Type: application/json" \
  -d '{"cartId": "0199b0a0-0000-7000-8000-000000000001"}'

docker compose exec kafka kafka-console-consumer --bootstrap-server localhost:9092 \
  --topic published_carts --from-beginning --timeout-ms 5000
```

The last record is your cart. Any records before it come from earlier runs and from the specifications. After five
seconds the consumer gives up waiting with a `TimeoutException`, which is how it ends.

Play the pricing system: start a second cart with the same product, then change the product's price.

```bash
curl -X POST http://localhost:5320/api/add-item -H "Content-Type: application/json" -d '{
  "cartId": "0199b0a0-0000-7000-8000-000000000002",
  "description": "Cappuccino", "image": "cappuccino.png", "price": 3.20,
  "itemId": "0199b0a0-0000-7000-8000-0000000000a2",
  "productId": "0199b0a0-0000-7000-8000-0000000000b1"
}'

docker compose exec -T kafka kafka-console-producer --bootstrap-server localhost:9092 --topic price_changes <<'EOF'
{"productId":"0199b0a0-0000-7000-8000-0000000000b1","oldPrice":3.20,"newPrice":3.40}
EOF

curl http://localhost:5320/api/carts/0199b0a0-0000-7000-8000-000000000002
```

The product leaves every cart that holds it, so the second cart is empty. So is the first one: the book doesn't say
whether a submitted cart is spared, and the sample behaves like the book's code, which doesn't spare it. That is one of
the model's open questions.

To see the model, run `dotnet run -- describe-event-model`. To see it with the specifications that illustrate each
rule, build first and run:

```bash
dotnet run -- describe-event-model --specs ../ShoppingCart.Specs/bin/Debug/net10.0/ShoppingCart.Specs.dll
```

## Testing it

The tests need the same PostgreSQL and Kafka. From this folder:

```bash
dotnet test --solution ShoppingCart.slnx
```

The 41 Bobcat specifications are the book's examples, one or more per rule of the model. Each one names the rule it
illustrates (`[BobcatSpec(Rule = "…")]`). They cover:

- every command, including each refusal;
- every view, including what it no longer shows;
- the two queries;
- both automations, end to end through their commands, and each one once more from the slice that records its
  trigger event, which proves the event really reaches it;
- a Publish Cart delivered twice, which publishes the cart once;
- both translations: once as a message the application handles, and once as plain JSON arriving on the Kafka topic.

They run against the real Kafka. A published cart really goes to `published_carts`. They also use the application's
own database and clear it before each specification, so the carts from "Running it" are gone after a test run.

## Walkthrough

Read the model first, then one chapter at a time, then the specifications.

1. [MODELING.md](MODELING.md): the modeling conversation, pass by pass. Each answer comes from the book, with its
   page. Where the book is silent, the model asks a question instead of inventing an answer.
2. The four chapter definitions, one `EventModelDefinition` each:
   - [ItemsModel.cs](ShoppingCart/Items/ItemsModel.cs)
   - [InventoryModel.cs](ShoppingCart/Inventory/InventoryModel.cs)
   - [PriceChangeModel.cs](ShoppingCart/PriceChange/PriceChangeModel.cs)
   - [SubmissionModel.cs](ShoppingCart/Submission/SubmissionModel.cs)

   Together they hold the slices, rules, refusals and the 19 open questions.
3. [Program.cs](ShoppingCart/Program.cs) sets up three kinds of view:
   - a live aggregation, the book's live report;
   - two async snapshots, the book's database projections, run by Wolverine's managed projection distribution;
   - an inline snapshot.

   It also sets up:
   - event forwarding to the automations;
   - Kafka listeners that take plain JSON and name their outside system;
   - the outbound publish through the durable outbox;
   - a retry policy for a lost optimistic-concurrency race;
   - camelCase JSON in Marten, so the streamed GET responses match the rest of the API.
4. Items, the state changes and the state view:
   - [Cart.cs](ShoppingCart/Items/Cart.cs): the aggregate.
   - [AddItem.cs](ShoppingCart/Items/AddItem.cs): a `Validate` refusing with `ProblemDetails`, an optional `[Entity]`
     lookup of the product's inventory, and a cart started by its first item.
   - [RemoveItem.cs](ShoppingCart/Items/RemoveItem.cs) and [ClearCart.cs](ShoppingCart/Items/ClearCart.cs).
   - [CartItems.cs](ShoppingCart/Items/CartItems.cs): the live view, and its query endpoint returning
     `StreamAggregate<CartItems>`, which folds the cart's events and writes the JSON straight to the response.
5. Inventory, a translation:
   - [ExternalInventoryChanged.cs](ShoppingCart/Inventory/ExternalInventoryChanged.cs): the outside message in, the
     internal event out, with no checks, as in the book. `Storage.AppendEvents<Product>` appends it without loading
     the product, and starts the product's stream on its first report.
   - [Product.cs](ShoppingCart/Product.cs): the stream both translations record into.
   - [Inventories.cs](ShoppingCart/Inventory/Inventories.cs): an async view, and its query endpoint returning
     `StreamOne<Inventories>`.
6. Price Change, an automation over a todo list:
   - [ExternalPriceChanged.cs](ShoppingCart/PriceChange/ExternalPriceChanged.cs): the second translation.
   - [CartsWithProducts.cs](ShoppingCart/PriceChange/CartsWithProducts.cs): the todo list.
   - [ArchiveItem.cs](ShoppingCart/PriceChange/ArchiveItem.cs): the processor that finds every cart holding the
     product and issues one `ArchiveItem` per cart, and the cart that decides which of its items to archive.
7. Submission, an automation that publishes to an outside system:
   - [SubmitCart.cs](ShoppingCart/Submission/SubmitCart.cs): a `LoadAsync` that reads the inventories of the cart's
     products, and a synchronous `Validate` that decides on them.
   - [SubmittedCartData.cs](ShoppingCart/Submission/SubmittedCartData.cs): an inline view.
   - [PublishCart.cs](ShoppingCart/Submission/PublishCart.cs): the processor, and the cart that publishes itself
     once, or records why it could not.
8. [ShoppingCart.Specs](ShoppingCart.Specs/) has one folder per chapter and one class per slice.
   [TestSupport.cs](ShoppingCart.Specs/TestSupport.cs) holds the shared host.

[BOOK.md](BOOK.md) maps every slice to its chapter and pages in the book and to the branch of Dilger's Kotlin code, and
compares the model with the book's.

## Where it came from

The domain, the slices, the rules and every example come from Martin Dilger, *Understanding Eventsourcing: Planning
and Implementing scalable Systems with Eventmodeling and Eventsourcing* (2024). Part II models the cart and Part III
implements it in Kotlin, Spring and Axon. That code is at
[dilgerma/eventsourcing-book](https://github.com/dilgerma/eventsourcing-book), one branch per chapter.

This sample is an independent implementation. It contains none of the book's text, figures, board or code. The book's
ideas are paraphrased, with page references, so you can look them up.
