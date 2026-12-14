using Marten;
using Microsoft.Extensions.AI;
using Wolverine;

namespace SagaWorkflows.HybridAgentLoop;

// Option A from the #4226 research, for comparison: the direction settled on the issue in September 2026.
// FunctionInvokingChatClient owns the whole loop inside one handler, and a side-effecting tool is an AIFunction whose
// invocation is IMessageBus.InvokeAsync. Nothing is recorded between model calls.

public record AskInline(Guid RunId, string Question);
public record InlineAnswered(Guid RunId, string Answer);
public record IssueRefundNow(Guid RunId, string Order);

public static class InlineAgentHandler
{
    public static async Task<InlineAnswered> Handle(AskInline command, HybridAgentModel agent, IMessageBus bus,
        CancellationToken cancellation)
    {
        var refund = AIFunctionFactory.Create(async (string order) =>
        {
            await bus.InvokeAsync(new IssueRefundNow(command.RunId, order), cancellation);
            return $"refunded order {order}";
        }, "issue_refund", "Refund an order in full");

        var response = await agent.Client.GetResponseAsync([new ChatMessage(ChatRole.User, command.Question)],
            HybridAgentModel.Options(command.RunId, [..agent.InlineReadTools, refund]), cancellation);

        return new InlineAnswered(command.RunId, response.Text);
    }

    // Commits in its own transaction, on its own MessageContext, before the outer handler finishes
    public static void Handle(IssueRefundNow command, IDocumentSession session, ToolLedger ledger)
    {
        ledger.Record("issue_refund", command.Order);
        session.Store(new RefundIssued { Id = Guid.NewGuid(), Order = command.Order, RunId = command.RunId });
    }

    public static void Handle(InlineAnswered _) { }
}
