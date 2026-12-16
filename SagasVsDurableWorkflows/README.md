# Sagas vs Durable Workflows

Eight sample workflows published for Temporal, Restate, Durable Functions and Dapr Workflow, rebuilt as ordinary
Wolverine sagas on Marten. The point is to see, scenario by scenario, where a saga is as good as a "workflow as code"
tool, where it's clumsier, and where something is really missing. [EVALUATION.md](EVALUATION.md) has the findings.

Four of the sagas (the money transfer, the trip, the order approval and the subscription) have since been rewritten with
the saga features that evaluation asked for: the undo stack, one `Compensate` method for a family of steps,
`[DiscardIfSagaMissing]` for late signals and `[ReplacesEarlierTimeouts]` for a moved deadline. The money transfer, the
trip and the subscription are also here as event-sourced sagas on the same messages. This is the code behind the "undo
stack" and "Replacing earlier timeouts" sections of Wolverine's [Sagas](https://wolverinefx.net/guide/durability/sagas.html)
guide.

Every domain was reimplemented from the original's description. No code was copied.

| Folder | Original | Tool | What it shows |
|--------|----------|------|---------------|
| [MoneyTransfer](SagaWorkflows/MoneyTransfer/) | [samples-dotnet/src/Saga](https://github.com/temporalio/samples-dotnet/tree/main/src/Saga) (MIT) | Temporal | Withdraw, deposit, a failing last step, undo newest first from the undo stack. One `Compensate(ITransferStep, ExceptionInfo)` for every step, `[Compensates]`, `[TerminalFailure]` |
| [TripBooking](SagaWorkflows/TripBooking/) | [patterns-use-cases/src/sagas](https://github.com/restatedev/examples/tree/main/typescript/patterns-use-cases/src/sagas) (MIT) | Restate | Flight, car, hotel. A refusal cancels in reverse order, each cancellation confirmed before the next: `PushUndo`, `UndoSequentially`, `UndoMessagesSince`. `RemoteFailure<T>`, `[RetainWhenCompleted]` |
| [OrderApproval](SagaWorkflows/OrderApproval/) | [examples/Workflow/WorkflowConsoleApp](https://github.com/dapr/dotnet-sdk/tree/master/examples/Workflow/WorkflowConsoleApp) (Apache 2.0) | Dapr Workflow | Manager approval with a timeout, signals and a status query over HTTP. `[DiscardIfSagaMissing]` for a signal that arrives after the order closed |
| [Subscriptions](SagaWorkflows/Subscriptions/) | [subscription-workflow-project-template-typescript](https://github.com/temporalio/subscription-workflow-project-template-typescript) (no license file; domain only) | Temporal | Trial, then monthly billing for months; cancel, change the price or the plan while it runs; query it, also after it ends. `[ReplacesEarlierTimeouts]`, `[SagaMissing(Discard)]` |
| [FanOutFanIn](SagaWorkflows/FanOutFanIn/) | [Fan-out/fan-in (cloud backup)](https://learn.microsoft.com/en-us/azure/durable-task/common/durable-task-fan-in-fan-out), also Restate's [parallelizework](https://github.com/restatedev/examples/tree/main/typescript/patterns-use-cases/src/parallelizework) | Durable Functions, Restate | Copy every file in parallel, add up the bytes. `Fault<T>` for a branch that fails, partitioned queues for the fan-in |
| [ChildWorkflows](SagaWorkflows/ChildWorkflows/) | [Sub-orchestrations](https://learn.microsoft.com/en-us/azure/durable-task/common/durable-task-sub-orchestrations) | Durable Functions | A rollout saga starts a provisioning saga per device and waits for them all |
| [Polling](SagaWorkflows/Polling/) | [samples-dotnet/src/Polling](https://github.com/temporalio/samples-dotnet/tree/main/src/Polling) (MIT), Durable Functions' [monitor pattern](https://learn.microsoft.com/en-us/azure/durable-task/common/durable-task-monitor) | Temporal, Durable Functions | Ask a slow system until the job is done, backing off, until an overall deadline. The saga reads `TimeProvider`, moves its deadline with `RescheduleScheduled`, cancels what it scheduled with `CancelScheduled`, and an endpoint lists it with `QueryScheduledAsync()` |
| [AgentLoop](SagaWorkflows/AgentLoop/) | [temporal-ai-agent](https://github.com/temporal-community/temporal-ai-agent) (MIT), Restate's [ai-examples](https://github.com/restatedev/ai-examples) tour of agents | Temporal, Restate | An LLM tool loop: parallel tool calls, a person approves the risky tool, a turn limit, a failed tool fed back to the model |
| [HybridAgentLoop](SagaWorkflows/HybridAgentLoop/) | Microsoft.Extensions.AI's `FunctionInvokingChatClient` | Microsoft.Extensions.AI | The same loop on `IChatClient`: FICC runs read-only tools inline inside a turn, the saga runs side-effecting and long-running tools as durable messages between turns. Both approval paths, a tool that answers days later, and a test showing the one-handler loop refunding twice |

The "activities" (the bank, the airline, the LLM...) are ordinary Wolverine handlers over in-memory fakes, in the
same folder as each saga. In a real system they would often be in another service; nothing in the sagas would
change.

## Packages and versions

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx, WolverineFx.Http, WolverineFx.Marten and Marten 10) | 7.0.1 |
| WolverineFx.RuntimeCompilation | 7.0.1 |
| Bobcat, Bobcat.Xunit, Bobcat.Generators (specs) | 1.3.7 |
| WolverineFx.Bobcat (specs) | 7.0.1 |
| Alba (tests and specs) | 9.0.0 |
| Microsoft.Extensions.AI (HybridAgentLoop) | 11.1.0 |
| xunit.v3 (tests and specs) | 4.0.4 |

Everything targets `net10.0`, set once in [Directory.Build.props](Directory.Build.props). Saga compensation
(`CompensatingSaga`, `Compensate`, `RemoteFailure<T>`, `[TerminalFailure]`, durable faults), the undo stack,
`[DiscardIfSagaMissing]`, `[ReplacesEarlierTimeouts]` and event-sourced sagas are all Wolverine 7.0.

## Running it

It needs PostgreSQL only. From the root of this repository:

```bash
docker compose up -d
cd SagasVsDurableWorkflows/SagaWorkflows
dotnet run
```

The application creates the `sagas_vs_durable_workflows` database and its `saga_workflows` schema when it starts, and
listens on `http://localhost:5251`. Then:

```bash
# Start a subscription with a two week trial, then move it to a weekly plan
curl -i -X POST http://localhost:5251/subscriptions -H "Content-Type: application/json" \
  -d '{"subscriptionId":"0b6f7d43-7c1a-4a3e-9d58-1c3c1f0c5e11","customerId":"c-1","trialPeriod":"14.00:00:00","billingPeriod":"30.00:00:00","maxBillingPeriods":3,"initialCharge":10}'
curl -X PUT http://localhost:5251/subscriptions/0b6f7d43-7c1a-4a3e-9d58-1c3c1f0c5e11/plan \
  -H "Content-Type: application/json" -d '{"charge":25,"billingPeriod":"7.00:00:00"}'
curl http://localhost:5251/subscriptions/0b6f7d43-7c1a-4a3e-9d58-1c3c1f0c5e11

# Place an order, and ask how it's doing
curl -i -X POST http://localhost:5251/orders -H "Content-Type: application/json" \
  -d '{"orderId":"6a0b1c2d-3e4f-4a5b-8c6d-7e8f9a0b1c2d","item":"forklift","quantity":1,"totalCost":75000}'
curl http://localhost:5251/orders/6a0b1c2d-3e4f-4a5b-8c6d-7e8f9a0b1c2d
```

The in-memory warehouse starts empty, so that order fails with "Insufficient inventory for forklift"; the tests stock
it first. With stock, an order over 50,000 waits for `POST /orders/{id}/approval` (`{"approved":true,"manager":"Grace"}`)
or two days; `POST /orders/{id}/comments` and `POST /orders/{id}/cancel` are the other two signals.

```bash
# Watch an export for an hour, see what the watch is waiting for, give it longer, then stop watching
curl -i -X POST http://localhost:5251/exports -H "Content-Type: application/json" \
  -d '{"exportWatchId":"3f2b8c1a-5d4e-4f6a-9b7c-8d9e0f1a2b3c","jobId":"job-1","giveUpAfter":"01:00:00"}'
curl http://localhost:5251/exports/3f2b8c1a-5d4e-4f6a-9b7c-8d9e0f1a2b3c/scheduled
curl -i -X POST http://localhost:5251/exports/3f2b8c1a-5d4e-4f6a-9b7c-8d9e0f1a2b3c/deadline \
  -H "Content-Type: application/json" -d '{"by":"00:30:00"}'
curl -i -X POST http://localhost:5251/exports/3f2b8c1a-5d4e-4f6a-9b7c-8d9e0f1a2b3c/stop
```

The `scheduled` endpoint lists the watch's next poll and its deadline, with when each runs and whether it can still be
changed; after the `deadline` call the deadline is half an hour later, and after `stop` the list is empty. The in-memory
reporting system answers "ready" on the first poll unless a test says otherwise, so leave out `stop` and the watch
finishes 30 seconds in, cancelling its own deadline.

`Workflows:Sagas` in [appsettings.json](SagaWorkflows/appsettings.json) picks which money transfer, trip and
subscription run: `Document` (the default) or `EventSourced`. The `SagaWorkflows (event sourced)` launch profile sets it:

```bash
dotnet run --launch-profile "SagaWorkflows (event sourced)"
```

The `GET` endpoints read document sagas, so `GET /subscriptions/{id}` answers 404 in that mode: the subscription is its
event stream there. `dotnet run -- saga-flow` draws every saga, its steps and the steps each `Compensate` covers.

## Testing it

```bash
dotnet test --solution SagasVsDurableWorkflows.slnx
dotnet test --project SagaWorkflows.Tests --filter-class "*TripBookingTests"
```

The tests need PostgreSQL. [SagaWorkflows.Tests](SagaWorkflows.Tests/) has 47 tests: the evaluation's, the polling
saga's and the two agent loops'. Most send a message (or an HTTP request through Alba) and wait for everything it set
off with a tracked session, time is moved forward with `PlayScheduledMessagesAsync()`, and a few call the saga's
methods directly, because they are pure functions.

The polling saga's tests were rewritten after the evaluation. [PollingTests.cs](SagaWorkflows.Tests/PollingTests.cs)
starts the application with a `FakeTimeProvider` as its `TimeProvider` and lets time pass with
`PlayScheduledMessagesAsync(advanceBy:)`, which plays only the scheduled messages that come due inside the window, in
the order they come due, and moves that clock to the instant each one was due. So the saga can have an overall deadline
scheduled at the start next to its first poll, and the tests check when it finished or gave up by the saga's own
clock. That is Wolverine 7's answer to the evaluation's note on testing timers; see
[Letting time pass](https://wolverinefx.net/guide/testing.html#letting-time-pass). The same tests list, move and cancel
the saga's scheduled messages; see
[Cancelling and rescheduling scheduled messages](https://wolverinefx.net/guide/messaging/scheduled-cancellation.html).

[SagaWorkflows.Specs](SagaWorkflows.Specs/) has [Bobcat](https://wolverinefx.net/guide/testing-with-bobcat.html)
specifications for the saga features: xUnit test methods that arrange the bank and the travel providers, act with
`WhenReceived()`, and assert what was sent, dead-lettered and scheduled, the undo stack, the compensation log and the
saga's status, rendered as Given / When / Then. [WorkflowServices.cs](SagaWorkflows.Specs/WorkflowServices.cs) starts
the application with Alba twice, once with its document sagas and once with its event-sourced sagas, each on a database
of its own. They cover one `Compensate` for a family of steps (and what the service says each one covers), the trip's
sequential unwind, a partial unwind, a cancellation that fails, the event-sourced trip saying why, the transfer's
compensation log, late signals for a closed order or subscription, superseded billing timeouts, and that each saga's
flow diagram draws exactly the failures the runtime compensates.

[Comparisons/](Comparisons/) has the order approval, money transfer and polling samples ported to NServiceBus,
MassTransit and Akka.NET, each with its own test project in that framework's usual test style. None of them need
PostgreSQL. What they show is in the last section of [EVALUATION.md](EVALUATION.md).

```bash
dotnet test --project Comparisons/NServiceBusWorkflows.Tests
dotnet test --project Comparisons/MassTransitWorkflows.Tests
dotnet test --project Comparisons/AkkaWorkflows.Tests
```

## Walkthrough

1. [Program.cs](SagaWorkflows/Program.cs) is the whole infrastructure: Marten, durable local queues, three error
   policies, the partitioned queues that the fan-in sagas need, and `Workflows:Sagas`.
2. [TripBooking/Trip.cs](SagaWorkflows/TripBooking/Trip.cs): the undo stack. Each booking pushes its cancellation
   before it is sent; a refusal tells the traveller why and unwinds the stack one confirmed cancellation at a time, in
   one returned tuple; no rooms gives back only the car.
3. [MoneyTransfer/Transfer.cs](SagaWorkflows/MoneyTransfer/Transfer.cs): one `Compensate` for every `ITransferStep`, an
   exact one for `Deposit`, and `[Compensates]` for the fraud screening step no signature shows.
4. [OrderApproval/Order.cs](SagaWorkflows/OrderApproval/Order.cs): `[DiscardIfSagaMissing]` on a `Handle` method and on a
   message type, and a `NotFound` that wins over both.
5. [Subscriptions/Messages.cs](SagaWorkflows/Subscriptions/Messages.cs) and
   [Subscriptions/Subscription.cs](SagaWorkflows/Subscriptions/Subscription.cs): `[ReplacesEarlierTimeouts]`, and a
   billing loop with no "is this the current period?" guard.
6. The `EventSourced*` sagas beside them: the same workflows with their state and their undo stack on an event stream.
7. [Polling/ExportWatch.cs](SagaWorkflows/Polling/ExportWatch.cs): a poll that reschedules itself with a growing wait,
   an overall deadline scheduled next to the first poll, the time read through `TimeProvider`, a deadline moved with
   `RescheduleScheduled`, and `CancelScheduled` for what the saga scheduled when it finishes or is stopped.
   [Polling/ExportEndpoints.cs](SagaWorkflows/Polling/ExportEndpoints.cs) lists them with
   `IMessageBus.QueryScheduledAsync()`.
8. [AgentLoop/AgentRun.cs](SagaWorkflows/AgentLoop/AgentRun.cs): the evaluation's agent loop against a scripted model,
   with the saga calling the model and running every tool as a message.
9. [HybridAgentLoop/HybridRun.cs](SagaWorkflows/HybridAgentLoop/HybridRun.cs) and
   [HybridAgentLoop/Agent.cs](SagaWorkflows/HybridAgentLoop/Agent.cs): the same loop on Microsoft.Extensions.AI.
   `FunctionInvokingChatClient` runs the read-only tools inline inside a turn; the saga runs side-effecting and
   long-running tools as durable messages between turns, waits for approvals with a timeout, and drops a late or
   duplicate signal for a finished run with `[DiscardIfSagaMissing]`. A 429 from the model retries the turn with a
   cooldown (`OnException<HttpRequestException>()` in Program.cs).

   Neither agent loop has an HTTP endpoint: they run only through their tests,
   [AgentLoopTests.cs](SagaWorkflows.Tests/AgentLoopTests.cs) and
   [HybridAgentLoopTests.cs](SagaWorkflows.Tests/HybridAgentLoopTests.cs).
10. The other two folders, FanOutFanIn and ChildWorkflows, are as the evaluation left them; every saga starts with a
    comment naming the original it was rebuilt from.

## Documentation snippets

Wolverine's docs quote these regions, which came from Wolverine's `SagaWorkflows` sample (see below). All keep their
original names:

| Region | File |
|--------|------|
| `sample_undo_stack_trip` | [TripBooking/Trip.cs](SagaWorkflows/TripBooking/Trip.cs) |
| `sample_compensate_returns_an_event_with_the_undo_sequence` | [TripBooking/EventSourcedTrip.cs](SagaWorkflows/TripBooking/EventSourcedTrip.cs) |
| `sample_compensate_a_family_of_steps` | [MoneyTransfer/Transfer.cs](SagaWorkflows/MoneyTransfer/Transfer.cs) |
| `sample_discard_if_saga_missing` | [OrderApproval/Order.cs](SagaWorkflows/OrderApproval/Order.cs) |
| `sample_replaces_earlier_timeouts` | [Subscriptions/Messages.cs](SagaWorkflows/Subscriptions/Messages.cs) |
| `sample_subscription_saga` | [Subscriptions/Subscription.cs](SagaWorkflows/Subscriptions/Subscription.cs) |

The code in them is this sample's: the trip carries its flight, car and hotel requests and tells the traveller why it
unwinds, the subscription has a trial and emails, and the order approval reserves stock first. The event-sourced trip
that returns its undo sequence in a tuple is `EventSourcedTrip` here (it was `EventSourcedTripThatSaysWhy`).

## Where it came from

The evaluation was written here, for [wolverine#5405](https://github.com/JasperFx/wolverine/issues/5405). Wolverine then
built the features it asked for and specified them in
[`src/Samples/SagaWorkflows`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/SagaWorkflows): the same four
workflows, as Bobcat specifications over two services in one test process. That sample was merged into this one: its
sagas' new features went into the money transfer, trip, order approval and subscription here, its event-sourced sagas
came along, and its specifications became [SagaWorkflows.Specs](SagaWorkflows.Specs/), against this application. Its
`TripThatSaysWhy` document saga became this sample's `Trip`, which returns `(TripCancelled, UndoSequence)`. Its separate
`EventSourcedTrip` (the undo stack on an event stream, without the tuples) is covered by `EventSourcedTrip` here.
