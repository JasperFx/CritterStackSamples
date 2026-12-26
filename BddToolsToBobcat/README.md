# From Reqnroll, Gauge and Cucumber to Bobcat

Ten scenarios from the published samples of [Reqnroll](https://reqnroll.net), [Gauge](https://gauge.org) and
[Cucumber](https://cucumber.io), rebuilt as [Bobcat](https://bobcat.jasperfx.net/) specifications. Each shows a
different feature of the original tool and what you'd write in Bobcat instead. Use it to look up a feature you know,
or to see how much code each approach takes.

A Bobcat specification is an ordinary xUnit test, so there are no `.feature` or `.spec` files here. The sentences come
from the step helpers, and the run prints them as Given, When and Then. The Bobcat docs page to read beside this is
[Writing Specifications](https://bobcat.jasperfx.net/marker-steps).

There is no database, broker or browser.

## Packages

| Package | Version |
|---|---|
| Bobcat, Bobcat.Xunit, Bobcat.Generators | 1.5.2 |
| xunit.v3 | 4.0.4 |
| Alba (scenario 10 only) | 9.0.0 |
| Target framework | `net10.0` |

## The scenarios

| | Original | Tool | What it shows | In Bobcat |
|---|---|---|---|---|
| 1 | [Vowel counts](https://github.com/getgauge/template-dotnet/blob/c7ed95841a81a76b1fd7fa63514803547aed3913/specs/example.spec) | Gauge | a context step, a plain scenario, a table | [VowelSpecs](BddToolsToBobcat.Specs/Gauge/VowelSpecs.cs): `[Step]` helpers with no keyword, a decision table |
| 2 | [Place an order](https://github.com/getgauge-examples/csharp-selenium/blob/b4e83bddfa39067ff15b421bd9eb8f490c744c88/Specs/PlaceOrder.spec) | Gauge | concepts: steps made of steps, two levels deep | [PlaceOrderSpecs](BddToolsToBobcat.Specs/Gauge/PlaceOrderSpecs.cs), [BookStoreSteps](BddToolsToBobcat.Specs/Gauge/BookStoreSteps.cs): a step helper that calls step helpers |
| 3 | [Customer log out](https://github.com/getgauge-examples/csharp-selenium/blob/b4e83bddfa39067ff15b421bd9eb8f490c744c88/Specs/CustomerLogout.spec) | Gauge | a data table that runs the scenario once per row | [CustomerLogOutSpecs](BddToolsToBobcat.Specs/Gauge/CustomerLogOutSpecs.cs): `[BobcatTheory]` and `[BobcatExamples]` |
| 4 | [Customer search from CSV](https://github.com/getgauge/gauge-example-csharp/blob/7edef5ce7649d9c887aea6b21676fa7ca4120b4d/specs/customer.spec) | Gauge | a table read from a CSV file | [CustomerSearchSpecs](BddToolsToBobcat.Specs/Gauge/CustomerSearchSpecs.cs): a one-line reader that returns a `StepTable` |
| 5 | [Chocolate sales](https://github.com/cucumber/compatibility-kit/blob/58042f638d15b90a1d01f71791daf4a663a05c2c/devkit/samples/rules/rules.feature) | Cucumber | `Rule` | [ChocolateSaleSpecs](BddToolsToBobcat.Specs/Cucumber/ChocolateSaleSpecs.cs): `[BobcatSpec(Rule = "…")]` |
| 6 | [Basic arithmetic](https://github.com/cucumber/cucumber-jvm-examples/blob/9afa17aaad1c9e2b03ccd6e67b139233a7dd38cb/calculator-java-junit-4/src/test/resources/com/example/calculator/basic_arithmetic.feature) | Cucumber | `Background`, and `Scenario Outline` with two `Examples` tables | [CalculatorSpecs](BddToolsToBobcat.Specs/Cucumber/CalculatorSpecs.cs): a shared first step, two `[BobcatExamples]` tables |
| 7 | [Shopping](https://github.com/cucumber/cucumber-jvm-examples/blob/9afa17aaad1c9e2b03ccd6e67b139233a7dd38cb/calculator-java-junit-4/src/test/resources/com/example/calculator/shopping.feature) | Cucumber | a doc string, a data table into objects, a custom parameter type | [ShoppingSpecs](BddToolsToBobcat.Specs/Cucumber/ShoppingSpecs.cs): a raw string argument, `TableRunner.BuildRows<T>`, a typed argument |
| 8 | [Voting for questions](https://github.com/reqnroll/Sample-ReqOverflow/blob/78153818b81d7c9a324af81b4e95f65aead705b4/ReqOverflow.Specs.Controller/Features/Question/VotingQuestions.feature) | Reqnroll | step classes sharing state through the container, a `[BeforeScenario]` hook, rules, a tag | [VotingSpecs](BddToolsToBobcat.Specs/Reqnroll/VotingSpecs.cs), [BoardSteps](BddToolsToBobcat.Specs/Reqnroll/BoardSteps.cs): a context object passed to the step classes, a new one per test, `[Trait]` |
| 9 | [Question suggestions](https://github.com/reqnroll/Sample-ReqOverflow/blob/78153818b81d7c9a324af81b4e95f65aead705b4/ReqOverflow.Specs.Controller/Features/Question/QuestionSuggestions.feature) | Reqnroll | `CreateSet`, `CompareToSet` with and without order, a `Scenario Outline` | [SuggestionSpecs](BddToolsToBobcat.Specs/Reqnroll/SuggestionSpecs.cs): `TableRunner.Run`, `SetVerificationComparer.Verify`, named `[BobcatExample]` rows |
| 10 | [Asking questions over HTTP](https://github.com/reqnroll/Sample-ReqOverflow/blob/78153818b81d7c9a324af81b4e95f65aead705b4/ReqOverflow.Specs.API/Features/Question/AskingQuestions.feature) | Reqnroll | HTTP steps against a hosted application, `CompareToInstance`, "now" in a table | [AskingQuestionsSpecs](BddToolsToBobcat.Specs/Reqnroll/AskingQuestionsSpecs.cs), [QuestionBoardHost](BddToolsToBobcat.Specs/Reqnroll/QuestionBoardHost.cs): `async` steps over Alba, `PropertyCells.Verify`, a clock shared with the application |

Every link goes to the version that was read. The licences are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Running it

You need the .NET 10 SDK. Run the specifications from this folder:

```bash
dotnet test --solution BddToolsToBobcat.slnx
dotnet test --solution BddToolsToBobcat.slnx --filter-trait "Tag=voting"      # by tag
dotnet test --solution BddToolsToBobcat.slnx --filter-trait "Rule=Only authenticated users can vote"
```

To read the specifications a run produced, use the Bobcat tool:

```bash
dotnet tool install -g Bobcat.Console
bobcat run BddToolsToBobcat.Specs --verbose
bobcat preview BddToolsToBobcat.Specs          # the same specifications, without running them
```

`QuestionBoard` is the small web application that scenarios 8 to 10 test. It also runs on its own, with everything in
memory:

```bash
cd QuestionBoard && dotnet run
curl -H 'Content-Type: application/json' -d '{"name":"Marvin","password":"139139"}' http://localhost:5280/api/users
curl -H 'Content-Type: application/json' -d '{"name":"Marvin","password":"139139"}' http://localhost:5280/api/login
```

The second call returns a token. Send it as an `X-Token` header to `POST /api/questions`.

## Testing it

The specifications are the tests: 31 of them, all passing. They cover the vowel counter, the book shop, the
calculator, the vending machine and the grocery shop, and the question board both directly and over HTTP.

## Walkthrough

1. **[VowelSpecs](BddToolsToBobcat.Specs/Gauge/VowelSpecs.cs)** is the smallest complete one. A specification calls
   step helpers, and `SpecAssert.Check` records a comparison without stopping the test.
2. **[BookStoreSteps](BddToolsToBobcat.Specs/Gauge/BookStoreSteps.cs)** shows Gauge's concepts. `PlaceOrder` calls
   `AddToCart` and `Checkout`, which call smaller steps, and the output nests the same way:

   ```
   ✓ Place order for "Beginning Ruby: From Novice to Professional". The cart should now contain 1 item(s)
     ✓ See items available for purchase
     ✓ Add "Beginning Ruby: From Novice to Professional" and the cart will now contain 1 item(s)
       ✓ Add item "Beginning Ruby: From Novice to Professional" to the cart
       ✓ Cart now contains 1 item(s)
     ✓ Checkout
       ✓ Press "Checkout"
       ✓ Show a message "Thank you for your purchase! We will ship it shortly!"
   ```

3. **[CalculatorSpecs](BddToolsToBobcat.Specs/Cucumber/CalculatorSpecs.cs)** is the scenario outline. Each row of
   `[BobcatExamples]` is a specification of its own, and the build checks the columns and cells against the method's
   parameters.
4. **[VotingSpecs](BddToolsToBobcat.Specs/Reqnroll/VotingSpecs.cs)** replaces a container and a hook with plain
   objects. xUnit creates the class again for every test, so the board starts clean each time.
5. **[SuggestionSpecs](BddToolsToBobcat.Specs/Reqnroll/SuggestionSpecs.cs)** compares a list with a table. Missing and
   extra rows are marked in the output, and `ordered: true` makes the order count.
6. **[AskingQuestionsSpecs](BddToolsToBobcat.Specs/Reqnroll/AskingQuestionsSpecs.cs)** makes real HTTP calls to the
   application in process. The specification stops the clock and the application reads the same one, so `NOW` in the
   table is exact.

## How much code each takes

Counted by [tools/CountLines.cs](tools/CountLines.cs), which downloads the originals and applies the same rules to
both sides. Run it from this folder with `dotnet run tools/CountLines.cs`.

| Scenario | Original: text + steps + support | Total | Bobcat: specs + steps + support | Total |
|---|---|---:|---|---:|
| 1. Vowel counts | 13 + 21 + 0 | 34 | 17 + 7 + 2 | 26 |
| 2. Place an order | 36 + 57 + 25 | 118 | 21 + 38 + 0 | 59 |
| 3. Customer log out | 15 + 30 + 25 | 70 | 12 + 14 + 0 | 26 |
| 4. Customer search from CSV | 9 + 16 + 41 | 66 | 11 + 7 + 2 | 20 |
| 5. Chocolate sales | 19 + 13 + 0 | 32 | 25 + 10 + 6 | **41** |
| 6. Basic arithmetic | 27 + 38 + 7 | 72 | 33 + 14 + 0 | 47 |
| 7. Shopping | 22 + 78 + 0 | 100 | 28 + 12 + 6 | 46 |
| 8. Voting for questions | 30 + 54 + 312 | 396 | 34 + 31 + 0 | 65 |
| 9. Question suggestions | 49 + 28 + 252 | 329 | 41 + 11 + 0 | 52 |
| 10. Asking questions over HTTP | 28 + 35 + 376 | 439 | 32 + 21 + 5 | 58 |

Read the totals with these in mind:

- **Bobcat takes more code for the chocolate sales** (5). That is the price of C# around very small scenarios: each one
  needs an attribute and a method signature where Gherkin needs one line, and the state needs declared fields where the
  TypeScript steps set properties on `this`. The vending machine adds 6 more, because the original does that sum inside
  its steps. Bobcat's specifications are also longer than the original text in 1, 4, 6, 7, 8 and 10. The savings come
  from the steps and the support code.
- **2, 3 and 4 aren't like for like.** The originals drive a real browser with Selenium, and these call an in-memory
  shop. The fair comparison for 2 is the spec with its concepts, which is 36 lines in Gauge. Here it is 46: 21 lines of
  specifications and 25 for the six composed steps. A composed step needs an attribute and a signature where a concept
  needs one heading.
- **6 and 7 are Java**, where getters and setters on the row classes add up. A C# record is one line.
- **The support code in 8, 9 and 10 is shared** by all of ReqOverflow's features, and it is a teaching sample with
  drivers and logging that a small project wouldn't have. Without it the originals are 84, 77 and 63 lines, against 65,
  52 and 53 here.

**What counts.** A line counts unless it is blank, a comment, free prose in a feature file, a `using` or `import`, a
namespace, or has no letter or digit in it (a lone brace, `"""`, `|---|`). Of a shared step class, only the steps a
scenario uses count. The application under test is left out, except where the original computes the answer in its own
step code (1, 5 and 7); there our class for it counts as support. Project files and test runner classes are left out.
[tools/sizes.json](tools/sizes.json) lists every file and line range.

## Where Bobcat falls short

Building these turned up six gaps, all in Bobcat 1.5.2:

| Issue | Seen in |
|---|---|
| [bobcat#1006](https://github.com/JasperFx/bobcat/issues/1006): `bobcat preview` leaves out constant tables | 1, 6, 7, 9, 10 |
| [bobcat#1007](https://github.com/JasperFx/bobcat/issues/1007): a multi-line string breaks the printed step | 7 |
| [bobcat#1008](https://github.com/JasperFx/bobcat/issues/1008): a run's output doesn't show the rule | 5, 8, 9, 10 |
| [bobcat#1009](https://github.com/JasperFx/bobcat/issues/1009): nowhere to describe a feature or a specification | 9 |
| [bobcat#1010](https://github.com/JasperFx/bobcat/issues/1010): examples tables can't be named | 6 |
| [bobcat#1011](https://github.com/JasperFx/bobcat/issues/1011): `NOW` against a `DateTimeOffset` prints only the timestamp | 10 |

Two differences are by design. There is no `Background`, so each specification calls the shared step on its first line.
There is no CSV support either: tables are meant to be in the test, where the build can check them. Scenario 4 shows
the one-line reader to write if you need a file.
