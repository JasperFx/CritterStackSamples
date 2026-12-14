using System.Diagnostics;
using Marten;
using Microsoft.Extensions.AI;
using SagaWorkflows.HybridAgentLoop;
using Wolverine.Tracking;

namespace SagaWorkflows.Tests;

// Spike for wolverine#4226: the hybrid loop (FICC inside a turn, a saga between turns) against real
// Microsoft.Extensions.AI 11.1.0, compared with option A (FICC owns the whole loop inside one handler)
public class HybridAgentLoopTests(AppFixture fixture) : WorkflowContext(fixture)
{
    private ScriptedChatClient Model => Service<ScriptedChatClient>();
    private ToolLedger Ledger => Service<ToolLedger>();

    private static string order() => Random.Shared.Next(100_000, 999_999).ToString();

    private async Task<int> refundsFor(string number)
    {
        await using var session = Host.DocumentStore().QuerySession();
        return await session.Query<RefundIssued>().CountAsync(x => x.Order == number);
    }

    private static void log(string line) => TestContext.Current.TestOutputHelper?.WriteLine(line);

    [Fact]
    public async Task read_only_tools_run_inline_and_the_run_answers_in_one_turn()
    {
        var number = order();
        var id = Guid.NewGuid();

        var session = await Run(new StartAgent(id, $"research order {number}", MaxTurns: 5));

        session.Executed.SingleMessage<HybridAnswered>().ShouldBe(new HybridAnswered(id,
            $"Order {number}: order {number}: 1 kettle, $40, delivered broken; damaged goods are refunded in full", 1));
        session.Executed.MessagesOf<TakeTurn>().Count().ShouldBe(1);
        Model.CallsFor(id).ShouldBe(2);
        Model.ViolationsFor(id).ShouldBeEmpty();
    }

    [Fact]
    public async Task a_side_effecting_tool_waits_for_approval_then_runs_as_a_durable_message()
    {
        var number = order();
        var id = Guid.NewGuid();

        var asked = await Run(new StartAgent(id, $"refund order {number}", MaxTurns: 5));

        var approval = asked.Executed.SingleMessage<ApprovalNeeded>();
        approval.Tool.ShouldBe("issue_refund");
        approval.GatedByFicc.ShouldBeFalse();
        (await refundsFor(number)).ShouldBe(0);

        // The transcript went through Marten. Check FICC's output survived the round trip
        var stored = await LoadSaga<HybridRun>(id);
        var contents = stored!.Transcript.SelectMany(x => x.Contents).ToList();
        contents.OfType<FunctionCallContent>().Select(x => x.Name).ShouldBe(["lookup_order", "refund_policy", "issue_refund"]);
        contents.OfType<FunctionResultContent>().Count().ShouldBe(2);
        var argument = contents.OfType<FunctionCallContent>().Single(x => x.Name == "issue_refund").Arguments!["order"];
        log($"Marten round trip: tool argument came back as {argument?.GetType().Name}");
        HybridTools.Text(argument).ShouldBe(number);

        var approved = await Run(new Approve(id, approval.ApprovalId, Approved: true));

        approved.Executed.SingleMessage<IssueRefund>().CallId.ShouldBe(approval.ApprovalId);
        approved.Executed.SingleMessage<HybridAnswered>().Answer.ShouldBe($"Done. refunded order {number}");
        (await refundsFor(number)).ShouldBe(1);
        Model.ViolationsFor(id).ShouldBeEmpty();
    }

    [Fact]
    public async Task option_a_a_429_after_the_refund_refunds_twice()
    {
        var number = order();
        var id = Guid.NewGuid();

        // Model calls: 1 lookups, 2 refund (invoked inline through InvokeAsync, committed), 3 answer: fails once
        Model.FailCallOnce(id, 3);

        var session = await Run(new AskInline(id, $"refund order {number}"));

        session.Executed.SingleMessage<InlineAnswered>().Answer.ShouldBe($"Done. refunded order {number}");

        // The retry of AskInline started the loop from the first model call. The model issued a new call id, the
        // refund ran again, and nothing in Wolverine could tell it was the same refund
        (await refundsFor(number)).ShouldBe(2);
        Ledger.Count("lookup_order", number).ShouldBe(2);
        Model.CallsFor(id).ShouldBe(6);
    }

    [Fact]
    public async Task hybrid_a_429_after_the_refund_does_not_refund_again()
    {
        var number = order();
        var id = Guid.NewGuid();

        // Model calls: 1 lookups, 2 refund call (unresolved, turn ends), 3 answer after the refund: fails once
        Model.FailCallOnce(id, 3);

        var asked = await Run(new StartAgent(id, $"refund order {number}", MaxTurns: 5));
        var approved = await Run(new Approve(id, asked.Executed.SingleMessage<ApprovalNeeded>().ApprovalId, true));

        approved.Executed.SingleMessage<HybridAnswered>().Answer.ShouldBe($"Done. refunded order {number}");

        // Only the failed turn was retried; the refund was its own committed step
        (await refundsFor(number)).ShouldBe(1);
        Ledger.Count("lookup_order", number).ShouldBe(1);
        Model.CallsFor(id).ShouldBe(4);
    }

    [Fact]
    public async Task hybrid_a_429_inside_a_turn_reruns_that_turns_inline_tools()
    {
        var number = order();
        var id = Guid.NewGuid();

        // Call 2 happens inside turn 1, after FICC ran the two inline lookups
        Model.FailCallOnce(id, 2);

        await Run(new StartAgent(id, $"research order {number}", MaxTurns: 5));

        // The honest cost of inline tools: the whole turn is the unit of durability, so they ran twice
        Ledger.Count("lookup_order", number).ShouldBe(2);
        Ledger.Count("refund_policy", number).ShouldBe(2);
    }

    [Fact]
    public async Task a_crash_between_the_effect_and_the_commit_runs_the_database_effect_once()
    {
        var number = order();
        var id = Guid.NewGuid();
        Service<Faults>().FailOnce($"issue_refund:{number}");

        var asked = await Run(new StartAgent(id, $"refund order {number}", MaxTurns: 5));
        var approval = asked.Executed.SingleMessage<ApprovalNeeded>();
        var approved = await Run(new Approve(id, approval.ApprovalId, true));

        approved.Executed.SingleMessage<HybridAnswered>().Answer.ShouldBe($"Done. refunded order {number}");

        // The refund row rolled back with the failed attempt: one row, from the attempt that committed
        Ledger.Count("issue_refund", number).ShouldBe(2);
        (await refundsFor(number)).ShouldBe(1);

        // The payment gateway is outside the transaction: it was called twice, with the same key both times
        var key = $"{id}:{approval.ApprovalId}";
        Service<PaymentGateway>().Calls.Count(x => x == key).ShouldBe(2);
        Service<PaymentGateway>().Refunds.Keys.Count(x => x == key).ShouldBe(1);
    }

    [Fact]
    public async Task a_long_running_tool_suspends_the_run_until_its_result_arrives()
    {
        var number = order();
        var id = Guid.NewGuid();

        var asked = await Run(new StartAgent(id, $"replace order {number}", MaxTurns: 5));
        log("Executed after the first turn: " + string.Join(", ", asked.Executed.AllMessages().Select(x => x.GetType().Name)));

        asked.Executed.MessagesOf<HybridStuck>().ShouldBeEmpty();
        var request = Service<Warehouse>().Requests.Single(x => x.HybridRunId == id);
        asked.Executed.MessagesOf<HybridAnswered>().ShouldBeEmpty();

        // FICC invoked neither call in the mixed response, so the inline lookup ran as a durable message as well
        asked.Executed.SingleMessage<LookupOrder>().Order.ShouldBe(number);
        (await LoadSaga<HybridRun>(id))!.InlineCallsRunDurably.ShouldBe(1);
        Ledger.Count("lookup_order", number).ShouldBe(1);

        // Days later, from outside the process
        var shipped = await Run(new ReplacementShipped(id, request.CallId, "TRACK-1"));

        shipped.Executed.SingleMessage<HybridAnswered>().Answer
            .ShouldBe("Replacement on its way: replacement shipped, tracking TRACK-1");
        Model.ViolationsFor(id).ShouldBeEmpty();
    }

    [Fact]
    public async Task an_inline_tool_behind_ficc_approval_survives_the_saga_round_trip()
    {
        var number = order();
        var id = Guid.NewGuid();

        var asked = await Run(new StartAgent(id, $"email order {number}", MaxTurns: 5));
        var approval = asked.Executed.SingleMessage<ApprovalNeeded>();
        approval.GatedByFicc.ShouldBeTrue();
        approval.Tool.ShouldBe("send_email");
        Ledger.Count("send_email", number).ShouldBe(0);

        var approved = await Run(new Approve(id, approval.ApprovalId, true));

        approved.Executed.SingleMessage<HybridAnswered>().Answer.ShouldBe($"Emailed: emailed the customer about order {number}");
        Ledger.Count("send_email", number).ShouldBe(1);
        Model.ViolationsFor(id).ShouldBeEmpty();
    }

    [Fact]
    public async Task a_declined_ficc_approval_is_a_result_the_model_sees()
    {
        var number = order();
        var id = Guid.NewGuid();

        var asked = await Run(new StartAgent(id, $"email order {number}", MaxTurns: 5));
        var declined = await Run(new Approve(id, asked.Executed.SingleMessage<ApprovalNeeded>().ApprovalId, false));

        var answer = declined.Executed.SingleMessage<HybridAnswered>().Answer;
        log("Answer after FICC rejected the call: " + answer);
        answer.ShouldContain("The user declined this action");
        Ledger.Count("send_email", number).ShouldBe(0);
        Model.ViolationsFor(id).ShouldBeEmpty();
    }

    [Fact]
    public async Task nobody_answering_a_ficc_approval_times_out_into_a_rejection()
    {
        var id = Guid.NewGuid();

        var asked = await Run(new StartAgent(id, $"email order {order()}", MaxTurns: 5));
        var timedOut = await asked.PlayScheduledMessagesAsync(TimeSpan.FromSeconds(30));

        timedOut.Executed.SingleMessage<HybridAnswered>().Answer.ShouldContain("Nobody approved this action in time");
    }

    [Fact]
    public async Task an_inline_loop_is_bounded_by_ficc_not_by_the_saga_turn_limit()
    {
        var id = Guid.NewGuid();

        var session = await Run(new StartAgent(id, $"find order {order()}", MaxTurns: 2));

        log($"Model calls: {Model.CallsFor(id)}; outcome: " + string.Join(", ",
            session.Executed.AllMessages().Where(x => x is HybridAnswered or HybridGaveUp or HybridStuck)));

        // One saga turn, many model calls: the saga's MaxTurns never saw them
        session.Executed.MessagesOf<TakeTurn>().Count().ShouldBe(1);
        Model.CallsFor(id).ShouldBeGreaterThan(2);
    }

    [Fact]
    public void ficc_output_survives_wolverines_message_serializer()
    {
        // The path a TurnCompleted or TakeTurn takes when it is recovered from the durable inbox after a crash
        var serializer = Service<Wolverine.Runtime.IWolverineRuntime>().Options.DefaultSerializer;
        var call = new FunctionCallContent("call_1", "send_email", new Dictionary<string, object?> { ["order"] = "123" });
        var original = new TurnCompleted(Guid.NewGuid(), 1,
        [
            new ChatMessage(ChatRole.Assistant, [call]),
            new ChatMessage(ChatRole.Tool, [new FunctionResultContent("call_1", "sent")]),
            new ChatMessage(ChatRole.Assistant, [new ToolApprovalRequestContent("ficc_call_1", call)])
        ]);

        var bytes = serializer.WriteMessage(original);
        var copy = (TurnCompleted)serializer.ReadFromData(typeof(TurnCompleted), new Wolverine.Envelope { Data = bytes });

        var contents = copy.Added.SelectMany(x => x.Contents).ToList();
        contents.Select(x => x.GetType().Name).ShouldBe(["FunctionCallContent", "FunctionResultContent", "ToolApprovalRequestContent"]);
        var argument = contents.OfType<FunctionCallContent>().Single().Arguments!["order"];
        log($"Wolverine serializer {serializer.GetType().Name}: argument came back as {argument?.GetType().Name}");
        HybridTools.Text(argument).ShouldBe("123");

        var request = contents.OfType<ToolApprovalRequestContent>().Single();
        request.RequestId.ShouldBe("ficc_call_1");
        ((FunctionCallContent)request.ToolCall).Name.ShouldBe("send_email");

        log("Marten serializer: " + Host.DocumentStore().Options.Serializer().GetType().Name);
    }

    [Fact]
    public async Task per_step_cost_inline_versus_durable_read_tools()
    {
        const int runs = 15;

        // Warm up both paths so code generation is not timed
        await Run(new StartAgent(Guid.NewGuid(), $"research order {order()}", 5, ToolMode.Hybrid));
        await Run(new StartAgent(Guid.NewGuid(), $"research order {order()}", 5, ToolMode.AllDurable));

        foreach (var mode in new[] { ToolMode.Hybrid, ToolMode.AllDurable, ToolMode.Hybrid, ToolMode.AllDurable })
        {
            var timer = Stopwatch.StartNew();
            var envelopes = 0;
            for (var i = 0; i < runs; i++)
            {
                var session = await Run(new StartAgent(Guid.NewGuid(), $"research order {order()}", 5, mode));
                session.Executed.SingleMessage<HybridAnswered>();
                envelopes += session.Executed.AllMessages().Count();
            }

            log($"{mode,-10} {timer.Elapsed.TotalMilliseconds / runs,7:F1} ms per run, {envelopes / runs} envelopes per run");
        }
    }
}
