using Marten;
using Microsoft.Extensions.AI;
using Wolverine;

namespace SagaWorkflows.HybridAgentLoop;

// The version to avoid, kept for comparison: FunctionInvokingChatClient owns the whole loop inside one handler, and a
// side-effecting tool is an AIFunction whose invocation is IMessageBus.InvokeAsync. Nothing is recorded between model
// calls, so when a model call fails after the refund and the handler is retried, the loop starts over, the model issues
// a new call id, and the refund runs again (see one_handler_loop_refunds_twice_when_a_later_model_call_fails)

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
