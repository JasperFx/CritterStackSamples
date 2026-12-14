using System.Text.Json;
using Marten;
using Microsoft.Extensions.AI;

namespace SagaWorkflows.HybridAgentLoop;

/// <summary>A tool that runs as a durable message: how to build that message from the model's call</summary>
public record DurableTool(string Name, bool NeedsApproval, Func<Guid, string, FunctionCallContent, object> Create);

public static class HybridTools
{
    /// <summary>
    /// Every tool's durable form, by the name the model knows it by. The read-only tools are here too, because FICC
    /// hands back an inline call unresolved when the same response also asks for a declaration-only tool
    /// </summary>
    public static readonly Dictionary<string, DurableTool> Durable = new()
    {
        ["issue_refund"] = new("issue_refund", NeedsApproval: true, (run, id, call) => new IssueRefund(run, id, call.Arg("order"))),
        ["ship_replacement"] = new("ship_replacement", false, (run, id, call) => new ShipReplacement(run, id, call.Arg("order"))),
        ["lookup_order"] = new("lookup_order", false, (run, id, call) => new LookupOrder(run, id, call.Arg("order"))),
        ["refund_policy"] = new("refund_policy", false, (run, id, call) => new CheckRefundPolicy(run, id, call.Arg("order")))
    };

    // A tool argument comes back as a string after a trip through Marten, and as a JsonElement after a trip through
    // Wolverine's own serializer (a TakeTurn recovered from the durable inbox), so read it either way
    public static string Arg(this FunctionCallContent call, string name)
    {
        if (call.Arguments is null || !call.Arguments.TryGetValue(name, out var value))
            throw new ArgumentException($"Tool call {call.CallId} ({call.Name}) has no '{name}' argument");

        return Text(value);
    }

    public static string Text(object? value) => value switch
    {
        null => "",
        string s => s,
        JsonElement { ValueKind: JsonValueKind.String } e => e.GetString()!,
        JsonElement e => e.GetRawText(),
        _ => value.ToString()!
    };

    public static string Lookup(ToolLedger ledger, string order)
    {
        ledger.Record("lookup_order", order);
        return $"order {order}: 1 kettle, $40, delivered broken";
    }

    public static string Policy(ToolLedger ledger, string order)
    {
        ledger.Record("refund_policy", order);
        return "damaged goods are refunded in full";
    }
}

/// <summary>FICC over whatever IChatClient is registered, and the tools the agent offers the model</summary>
public class HybridAgentModel
{
    public const int MaximumIterationsPerTurn = 6;

    public HybridAgentModel(IChatClient model, ToolLedger ledger)
    {
        // FICC's own limit is what bounds the loop inside a turn. The saga's MaxTurns only counts turns
        Client = new FunctionInvokingChatClient(model) { MaximumIterationsPerRequest = MaximumIterationsPerTurn };

        // Read-only: FICC invokes these inline, inside the turn
        var lookup = AIFunctionFactory.Create((string order) => HybridTools.Lookup(ledger, order), "lookup_order", "Look up an order");
        var policy = AIFunctionFactory.Create((string order) => HybridTools.Policy(ledger, order), "refund_policy", "The refund policy for an order");
        InlineReadTools = [lookup, policy];

        // Declared to the model, never invoked by FICC: the saga runs these as messages
        var refund = AIFunctionFactory.Create((string order) => "", "issue_refund", "Refund an order in full").AsDeclarationOnly();
        var ship = AIFunctionFactory.Create((string order) => "", "ship_replacement", "Ship a replacement").AsDeclarationOnly();

        // Inline, but FICC asks for a person's yes first
        var email = new ApprovalRequiredAIFunction(AIFunctionFactory.Create((string order) =>
        {
            ledger.Record("send_email", order);
            return $"emailed the customer about order {order}";
        }, "send_email", "Email the customer"));

        var search = AIFunctionFactory.Create((string order) =>
        {
            ledger.Record("search", order);
            return "nothing found";
        }, "search", "Search everything");

        Tools = [lookup, policy, refund, ship, email, search];
    }

    public FunctionInvokingChatClient Client { get; }
    public AITool[] InlineReadTools { get; }
    public IList<AITool> Tools { get; }

    // The run id rides along so the scripted model can tell runs apart; a real model does not need it
    public static ChatOptions Options(Guid runId, IList<AITool> tools) => new()
    {
        Tools = tools,
        AdditionalProperties = new AdditionalPropertiesDictionary { ["run_id"] = runId.ToString() }
    };
}

public static class HybridAgentHandler
{
    // The model call is a message on its own queue: retries, parallelism caps and rate limits apply to it
    public static async Task<TurnCompleted> Handle(TakeTurn command, HybridAgentModel agent, CancellationToken cancellation)
    {
        var response = await agent.Client.GetResponseAsync(command.Conversation,
            HybridAgentModel.Options(command.HybridRunId, agent.Tools), cancellation);

        return new TurnCompleted(command.HybridRunId, command.Turn, response.Messages.ToList());
    }

    // A side effect in our own database plus one outside it. The refund row, the inbox mark and the outgoing
    // DurableToolFinished commit together; the gateway call cannot, so it carries an idempotency key that is stable
    // across redeliveries because the call id was recorded in the saga before this message was sent
    public static DurableToolFinished Handle(IssueRefund command, IDocumentSession session, PaymentGateway gateway, Faults faults,
        ToolLedger ledger)
    {
        ledger.Record("issue_refund", command.Order);
        gateway.Refund($"{command.HybridRunId}:{command.CallId}", command.Order);
        session.Store(new RefundIssued { Id = Guid.NewGuid(), Order = command.Order, RunId = command.HybridRunId, CallId = command.CallId });

        // Test hook: fail once here, after the effect and before the commit
        faults.ThrowIfScheduled($"issue_refund:{command.Order}");

        return new DurableToolFinished(command.HybridRunId, command.CallId, $"refunded order {command.Order}");
    }

    // Long-running: this only places the request. The answer arrives later as ReplacementShipped
    public static void Handle(ShipReplacement command, Warehouse warehouse, ToolLedger ledger)
    {
        ledger.Record("ship_replacement", command.Order);
        warehouse.Requests.Enqueue(command);
    }

    public static DurableToolFinished Handle(LookupOrder command, ToolLedger ledger)
        => new(command.HybridRunId, command.CallId, HybridTools.Lookup(ledger, command.Order));

    public static DurableToolFinished Handle(CheckRefundPolicy command, ToolLedger ledger)
        => new(command.HybridRunId, command.CallId, HybridTools.Policy(ledger, command.Order));

    public static void Handle(ApprovalNeeded request, ApprovalInbox inbox) => inbox.Requests.Enqueue(request);

    public static void Handle(HybridAnswered _) { }
    public static void Handle(HybridGaveUp _) { }
    public static void Handle(HybridStuck _) { }
}

public static class HybridAgentLoopRegistration
{
    public static IServiceCollection AddHybridAgentLoop(this IServiceCollection services)
    {
        // Swap the scripted model for a real provider's IChatClient
        services.AddSingleton<ScriptedChatClient>();
        services.AddSingleton<IChatClient>(s => s.GetRequiredService<ScriptedChatClient>());

        services.AddSingleton<HybridAgentModel>();
        services.AddSingleton<ToolLedger>();
        services.AddSingleton<PaymentGateway>();
        services.AddSingleton<Faults>();
        services.AddSingleton<Warehouse>();
        services.AddSingleton<ApprovalInbox>();
        return services;
    }
}
