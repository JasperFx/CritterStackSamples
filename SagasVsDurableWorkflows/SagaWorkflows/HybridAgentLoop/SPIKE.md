# Hybrid agent loop spike (wolverine#4226)

The question: can `FunctionInvokingChatClient` (FICC) keep the model loop **inside** a turn while a Wolverine saga owns
the loop **between** turns, so that every tool with a side effect, a long run time or a human in front of it is a
durable message? And how does that compare with the direction settled on #4226 in September 2026 (FICC owns the whole
loop inside one handler; tools dispatch through `IMessageBus.InvokeAsync`)?

Built on Microsoft.Extensions.AI **11.1.0** (the full package; FICC is not in Abstractions), Wolverine 7.0.1,
Marten 10.0.1, PostgreSQL. The model is a scripted `IChatClient` that issues a fresh call id on every call, can fail a
given call once with a 429, and flags any request a real provider would refuse (a tool call without its result
straight after it, or approval content reaching the model).

| File | What it is |
|---|---|
| `HybridRun.cs` | The saga: stores the transcript as MEAI `ChatMessage`s, runs unresolved calls as messages, gates approvals, starts the next turn |
| `Model.cs` | `TakeTurn` handler (FICC over the scripted model), durable tool handlers, the tool registry, test doubles |
| `InlineAgent.cs` | Option A, the settled direction, for comparison |
| `../../SagaWorkflows.Tests/HybridAgentLoopTests.cs` | 13 tests; the whole sample suite (47) passes with the spike in |

## How the hybrid works

1. `StartAgent` starts `HybridRun`, which sends `TakeTurn` to the `agent-turns` local queue.
2. `TakeTurn` calls FICC. Read-only tools are real `AIFunction`s and run inline. Side-effecting and long-running tools
   are `AsDeclarationOnly()`, so FICC ends the turn with those calls unresolved. `send_email` is an
   `ApprovalRequiredAIFunction`, so FICC ends the turn with a `ToolApprovalRequestContent` instead.
3. The saga appends what FICC returned, then for each unresolved call sends the tool's own message
   (`IssueRefund`, `ShipReplacement`, ...) or, for tools that need a person, `ApprovalNeeded` plus a `TimeoutMessage`.
4. A tool's result (`DurableToolFinished`, or `ReplacementShipped` days later from outside) becomes a
   `FunctionResultContent`. When nothing is outstanding the saga sends the next `TakeTurn` with the transcript.

## Findings

**1. The crash comparison comes out as the research predicted, now with a test on each side.**
A 429 on the model call after the refund:
- Option A (`option_a_a_429_after_the_refund_refunds_twice`): the retry of the outer handler restarts the loop, the
  model issues a new call id, and the refund runs again. Two refund rows, both lookups ran twice, six model calls.
- Hybrid (`hybrid_a_429_after_the_refund_does_not_refund_again`): only the failed `TakeTurn` is retried. One refund row,
  four model calls.

**2. A database effect commits with the inbox mark and the tool's result; an external effect gets a stable key.**
`a_crash_between_the_effect_and_the_commit_runs_the_database_effect_once` makes `IssueRefund` throw after writing the
refund row and calling the payment gateway. The row rolls back with the attempt, so there is one row. The gateway was
called twice, both times with the key `{runId}:{callId}`. The key is stable because the call id was recorded in the
saga before the message was sent, and that is what the provider's call id cannot give option A.
This is an exception before the commit, which takes the same redelivery path as a crash. A real kill after the commit
was not tested; it relies on the inbox mark sharing the session's transaction (`DocumentSessionOutboxCommit` in
Wolverine.RDBMS).

**3. Inline tools keep the crash window; the turn is their unit of durability.**
A 429 inside a turn re-ran both inline lookups (`hybrid_a_429_inside_a_turn_reruns_that_turns_inline_tools`). Inline
must mean read-only or idempotent.

**4. FICC invokes nothing when one response mixes an inline tool and a declaration-only tool.**
For `[lookup_order (inline), ship_replacement (declaration-only)]`, FICC returned both calls unresolved. The first run
of the spike stopped there. Consequence: every tool needs a durable form, and the saga runs whatever comes back
unresolved as a message (`a_long_running_tool_suspends_the_run_until_its_result_arrives` checks the inline lookup ran
as `LookupOrder`). This suits "a tool is a message type": inline is `InvokeAsync` on it, durable is sending it.

**5. FICC's approval round trip survives saga storage.**
The `ToolApprovalRequestContent` was stored in Marten, answered on a later message with `CreateResponse(approved, reason)`,
and FICC invoked or rejected the call at the start of the next turn, with no provider-rule violations. A rejection
reaches the model as `Tool call invocation rejected. {reason}`. The 1-hour `TimeoutMessage` turns into a rejection.
Only single-call approvals were exercised; the multi-call ordering defects (dotnet/extensions #7834, #7916) were not.

**6. A durable tool cannot also be a FICC approval tool.**
`ApprovalRequiredAIFunction` takes an `AIFunction`, and `AsDeclarationOnly()` returns an `AIFunctionDeclaration`. So
a side-effecting durable tool, the case that most needs approval, is gated by the saga, and inline tools by FICC. Two
approval paths, one `ApprovalNeeded` message for both in the spike.

**7. The saga's turn limit does not bound FICC's inner loop.**
With `MaximumIterationsPerRequest = 6`, a model that keeps calling an inline tool made 7 calls in one saga turn (the
last with tools removed, so it answered). `MaxTurns: 2` never saw them. A budget has to count model calls, which means
a `DelegatingChatClient` or `FunctionInvoker` counter, not the saga's turn count.

**8. The same transcript comes back with different CLR types depending on the path.**
MEAI's polymorphic content (`FunctionCallContent`, `FunctionResultContent`, `ToolApprovalRequestContent` with its
nested call) round-trips through both Marten and Wolverine's serializer. But a tool argument comes back from Marten 10
as `string` and from Wolverine's `SystemTextJsonSerializer` as `JsonElement` (the recovery path for `TakeTurn`). Any
code that reads `FunctionCallContent.Arguments` has to accept both.

**9. Per-step cost: roughly twice the time for 2.5 times the envelopes.**
For a two-lookup question, hybrid was 4 envelopes per run and all-durable was 10. Per run, under tracked sessions on
local PostgreSQL: hybrid 3.6 to 14.8 ms, all-durable 10.3 to 24.5 ms across three test runs. That is about 1 to 2 ms
per extra durable step, noisy and including tracking overhead. Against a real model call (hundreds of ms to seconds)
it is small; it is not a benchmark.

**10. Model calls became governable for free.** `TakeTurn` is a message on its own queue, so the 429 was retried by
the ordinary `RetryTimes(2)` policy, and parallelism caps, rate limits and dead-lettering apply to model calls
without new code. Tier 1's `LlmCallout` controls do not reach FICC's calls inside a turn, though.

## Not covered

A real process kill; token streaming; an actor as the single writer; concurrent user messages to one run; multi-call
approvals; a real model. The transcript is still copied into every `TakeTurn`, as in the original sample.

## What it suggests for #4226

The hybrid is viable on today's MEAI without workarounds beyond finding 4. What Wolverine would ship is roughly
`HybridRun` (about 150 lines): unresolved-call dispatch, approval bookkeeping for both paths, result recording, the
next-turn rule and a stale-turn guard. A tool registry where each `[AgentTool]` message type has an inline form
(`InvokeAsync`) and a durable form (send) would cover findings 1 to 4. Findings 6 to 8 are API decisions: one
approval model or two, a model-call budget below the turn, and argument binding that tolerates both serializers.
