using Wolverine;

namespace Ponger;

#region sample_pinghandler_rabbitmq
public static class PingHandler
{
    // Simple message handler for the PingMessage message type. The
    // first argument is the message, anything else is passed in by Wolverine
    public static RespondToSender Handle(PingMessage message, ILogger logger)
    {
        logger.LogInformation("Got ping #{Number}", message.Number);

        // This sends the response message back to the original sender.
        // Wolverine uses message headers to embed the reply address for
        // exactly this use case
        return Respond.ToSender(new PongMessage(message.Number));
    }
}
#endregion
