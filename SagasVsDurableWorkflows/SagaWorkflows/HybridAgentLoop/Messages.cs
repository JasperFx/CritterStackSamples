using JasperFx.Core;
using Microsoft.Extensions.AI;
using Wolverine;

namespace SagaWorkflows.HybridAgentLoop;

// Spike for wolverine#4226: the "hybrid" agent loop. Microsoft.Extensions.AI's FunctionInvokingChatClient (FICC) runs
// the model loop for one turn and invokes the fast, read-only tools inline. Every tool that has a side effect, takes
// a long time, or needs a person is declared to the model but never invoked by FICC: the turn ends with that call
// unresolved, and the saga takes over: it runs the tool as a durable message, waits for its result or a person, and
// starts the next turn when nothing is outstanding.

/// <summary>How the read-only tools run. The side-effecting and long-running tools are durable in every mode</summary>
public enum ToolMode
{
    /// <summary>lookup_order and refund_policy are invoked inline by FICC inside the turn</summary>
    Hybrid,

    /// <summary>lookup_order and refund_policy are durable messages too: one step per tool call</summary>
    AllDurable
}

public record StartAgent(Guid HybridRunId, string Question, int MaxTurns, ToolMode Mode = ToolMode.Hybrid);

/// <summary>One model turn: FICC calls the model, runs inline tools, and stops at the first unresolved call</summary>
public record TakeTurn(Guid HybridRunId, int Turn, ToolMode Mode, List<ChatMessage> Conversation);

/// <summary>The messages one turn added to the conversation, exactly as FICC returned them</summary>
public record TurnCompleted(Guid HybridRunId, int Turn, List<ChatMessage> Added);

// Durable tools. Each one is an ordinary message type, which is what [AgentTool] would generate an AIFunction over
public record IssueRefund(Guid HybridRunId, string CallId, string Order);
public record ShipReplacement(Guid HybridRunId, string CallId, string Order);
public record LookupOrder(Guid HybridRunId, string CallId, string Order);
public record CheckRefundPolicy(Guid HybridRunId, string CallId, string Order);

/// <summary>A durable tool's result, on its way back to the saga</summary>
public record DurableToolFinished(Guid HybridRunId, string CallId, string Result);

/// <summary>The warehouse answering a replacement request, possibly days later, from outside this process</summary>
public record ReplacementShipped(Guid HybridRunId, string CallId, string Tracking);

// Human in the loop. ApprovalId is the tool call id for a tool the saga gates, or FICC's approval request id for a
// tool wrapped in ApprovalRequiredAIFunction
public record ApprovalNeeded(Guid HybridRunId, string ApprovalId, string Tool, bool GatedByFicc);
public record Approve(Guid HybridRunId, string ApprovalId, bool Approved);
public record ApprovalTimedOut(Guid HybridRunId, string ApprovalId) : TimeoutMessage(1.Hours());

public record HybridAnswered(Guid HybridRunId, string Answer, int Turns);
public record HybridGaveUp(Guid HybridRunId, int Turns);

/// <summary>The model asked for a tool this design cannot place: neither invoked inline nor registered as durable</summary>
public record HybridStuck(Guid HybridRunId, string Tool, string Reason);
