using JasperFx.Core;
using Microsoft.Extensions.AI;
using Wolverine;

namespace SagaWorkflows.HybridAgentLoop;

// An LLM agent built on Microsoft.Extensions.AI, with Wolverine for durability. FunctionInvokingChatClient (FICC) runs
// the model loop for one turn and invokes the fast, read-only tools inline. Every tool that has a side effect, takes a
// long time or needs a person is declared to the model but never invoked by FICC: the turn ends with that call
// unresolved, and the HybridRun saga takes over. It runs the tool as a durable message, waits for its result or for a
// person, and starts the next turn once nothing is outstanding.

public record StartAgent(Guid HybridRunId, string Question, int MaxTurns);

// One model turn: FICC calls the model, runs the inline tools, and stops at the first unresolved call
public record TakeTurn(Guid HybridRunId, int Turn, List<ChatMessage> Conversation);

// The messages one turn added to the conversation, exactly as FICC returned them
public record TurnCompleted(Guid HybridRunId, int Turn, List<ChatMessage> Added);

// Durable tools. Each one is an ordinary message type, carrying the model's call id
public record IssueRefund(Guid HybridRunId, string CallId, string Order);
public record ShipReplacement(Guid HybridRunId, string CallId, string Order);
public record LookupOrder(Guid HybridRunId, string CallId, string Order);
public record CheckRefundPolicy(Guid HybridRunId, string CallId, string Order);

// A durable tool's result, on its way back to the saga
public record DurableToolFinished(Guid HybridRunId, string CallId, string Result);

// The warehouse answering a replacement request, possibly days later, from outside this process
public record ReplacementShipped(Guid HybridRunId, string CallId, string Tracking);

// Human in the loop. ApprovalId is the tool call id for a durable tool the saga gates, or FICC's approval request id
// for an inline tool wrapped in ApprovalRequiredAIFunction
public record ApprovalNeeded(Guid HybridRunId, string ApprovalId, string Tool, bool GatedByFicc);
public record Approve(Guid HybridRunId, string ApprovalId, bool Approved);
public record ApprovalTimedOut(Guid HybridRunId, string ApprovalId) : TimeoutMessage(1.Hours());

public record HybridAnswered(Guid HybridRunId, string Answer, int Turns);
public record HybridGaveUp(Guid HybridRunId, int Turns);

// The model asked for a tool with no durable form, and FICC handed the call back unresolved
public record HybridStuck(Guid HybridRunId, string Tool, string Reason);
