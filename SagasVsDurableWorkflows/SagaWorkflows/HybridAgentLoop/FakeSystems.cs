using System.Collections.Concurrent;
using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace SagaWorkflows.HybridAgentLoop;

/// <summary>
/// A scripted stand-in for an LLM behind Microsoft.Extensions.AI's IChatClient. It picks its next move from the tool
/// results already in the conversation, issues a fresh call id on every call (as a real model does when it is asked
/// again), can fail a given call with a 429 once, and checks every request against the rules a real provider enforces
/// </summary>
public class ScriptedChatClient : IChatClient
{
    private readonly ConcurrentDictionary<string, int> _calls = new();
    private readonly ConcurrentDictionary<string, int> _failOnCall = new();

    /// <summary>Requests a real provider would have refused: "run id: problem"</summary>
    public ConcurrentBag<string> Violations { get; } = [];

    public int CallsFor(Guid runId) => _calls.GetValueOrDefault(runId.ToString());
    public string[] ViolationsFor(Guid runId) => Violations.Where(x => x.StartsWith(runId.ToString())).ToArray();

    /// <summary>The model call with this number (1-based, counted across the whole run) fails once with a 429</summary>
    public void FailCallOnce(Guid runId, int callNumber) => _failOnCall[runId.ToString()] = callNumber;

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var run = options?.AdditionalProperties?.TryGetValue("run_id", out var value) == true ? value?.ToString() ?? "none" : "none";
        var number = _calls.AddOrUpdate(run, 1, (_, count) => count + 1);

        if (_failOnCall.TryGetValue(run, out var failing) && failing == number && _failOnCall.TryRemove(run, out _))
        {
            throw new HttpRequestException("429 Too Many Requests", null, HttpStatusCode.TooManyRequests);
        }

        var history = messages.ToList();
        checkProviderRules(run, history);

        var question = history.First(x => x.Role == ChatRole.User).Text;
        var order = question.Split(' ')[^1];
        var results = ToolResults(history);
        var toolsOffered = options?.Tools?.Select(x => x.Name).ToHashSet() ?? [];

        var reply = question.Split(' ')[0] switch
        {
            "refund" when !results.ContainsKey("lookup_order") || !results.ContainsKey("refund_policy")
                => calls(("lookup_order", order), ("refund_policy", order)),
            "refund" when !results.ContainsKey("issue_refund") => calls(("issue_refund", order)),
            "refund" => text($"Done. {results["issue_refund"]}"),

            "research" when !results.ContainsKey("lookup_order") || !results.ContainsKey("refund_policy")
                => calls(("lookup_order", order), ("refund_policy", order)),
            "research" => text($"Order {order}: {results["lookup_order"]}; {results["refund_policy"]}"),

            // One response asking for an inline tool and a long-running durable tool at the same time
            "replace" when !results.ContainsKey("lookup_order") || !results.ContainsKey("ship_replacement")
                => calls(("lookup_order", order), ("ship_replacement", order)),
            "replace" => text($"Replacement on its way: {results["ship_replacement"]}"),

            "email" when !results.ContainsKey("send_email") => calls(("send_email", order)),
            "email" => text($"Emailed: {results["send_email"]}"),

            // Keeps searching as long as it is offered the search tool; answers once it isn't
            "find" when toolsOffered.Contains("search") => calls(("search", order)),
            "find" => text("I could not find it"),

            _ => text("I don't know how to help with that")
        };

        return Task.FromResult(new ChatResponse(reply));
    }

    /// <summary>The latest result per tool name, matched through the call ids in the conversation</summary>
    public static Dictionary<string, string> ToolResults(IEnumerable<ChatMessage> history)
    {
        var contents = history.SelectMany(x => x.Contents).ToList();
        var names = new Dictionary<string, string>();
        foreach (var call in contents.OfType<FunctionCallContent>()) names[call.CallId] = call.Name;

        var results = new Dictionary<string, string>();
        foreach (var result in contents.OfType<FunctionResultContent>())
        {
            if (names.TryGetValue(result.CallId, out var name)) results[name] = HybridTools.Text(result.Result);
        }

        return results;
    }

    private static ChatMessage calls(params (string Tool, string Order)[] requested)
        => new(ChatRole.Assistant, requested
            .Select(x => (AIContent)new FunctionCallContent($"call_{Guid.NewGuid():N}"[..13], x.Tool,
                new Dictionary<string, object?> { ["order"] = x.Order }))
            .ToList());

    private static ChatMessage text(string answer) => new(ChatRole.Assistant, answer);

    // What OpenAI and Anthropic refuse: approval content (FICC's own bookkeeping) reaching the model, and a tool call
    // without its result in the tool messages that immediately follow it
    private void checkProviderRules(string run, List<ChatMessage> history)
    {
        for (var i = 0; i < history.Count; i++)
        {
            var contents = history[i].Contents;
            if (contents.Any(x => x is ToolApprovalRequestContent or ToolApprovalResponseContent))
            {
                Violations.Add($"{run}: message {i} sends approval content to the model");
            }

            var callIds = contents.OfType<FunctionCallContent>().Where(x => !x.InformationalOnly).Select(x => x.CallId).ToList();
            if (callIds.Count == 0) continue;

            var answered = history.Skip(i + 1).TakeWhile(x => x.Role == ChatRole.Tool)
                .SelectMany(x => x.Contents).OfType<FunctionResultContent>().Select(x => x.CallId).ToHashSet();
            foreach (var missing in callIds.Where(x => !answered.Contains(x)))
            {
                Violations.Add($"{run}: call {missing} in message {i} has no result right after it");
            }
        }
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates()) yield return update;
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
        => serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}

/// <summary>Counts every tool invocation, by "tool:order", wherever it ran</summary>
public class ToolLedger
{
    public ConcurrentDictionary<string, int> Invocations { get; } = new();
    public int Count(string tool, string order) => Invocations.GetValueOrDefault($"{tool}:{order}");
    public void Record(string tool, string order) => Invocations.AddOrUpdate($"{tool}:{order}", 1, (_, n) => n + 1);
}

/// <summary>An external payment API that is not in our database. It dedupes on the idempotency key it is given</summary>
public class PaymentGateway
{
    public ConcurrentBag<string> Calls { get; } = [];
    public ConcurrentDictionary<string, string> Refunds { get; } = new();

    public void Refund(string idempotencyKey, string order)
    {
        Calls.Add(idempotencyKey);
        Refunds.TryAdd(idempotencyKey, order);
    }
}

/// <summary>Faults injected into tool handlers: the key fails once, after the tool's effect and before the commit</summary>
public class Faults
{
    private readonly ConcurrentDictionary<string, bool> _once = new();
    public void FailOnce(string key) => _once[key] = true;

    public void ThrowIfScheduled(string key)
    {
        if (_once.TryRemove(key, out _)) throw new InvalidOperationException($"Simulated crash in {key} after its effect, before the commit");
    }
}

public class Warehouse
{
    public ConcurrentQueue<ShipReplacement> Requests { get; } = new();
}

public class ApprovalInbox
{
    public ConcurrentQueue<ApprovalNeeded> Requests { get; } = new();
}

/// <summary>Refunds are rows in our own database, written in the same transaction as the handler's inbox mark</summary>
public class RefundIssued
{
    public Guid Id { get; set; }
    public string Order { get; set; } = "";
    public Guid RunId { get; set; }
    public string? CallId { get; set; }
}
