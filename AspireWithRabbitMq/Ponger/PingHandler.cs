namespace AspireWithRabbitMq.Ponger;

public static class PingHandler
{
    // The returned PongMessage is a cascading message, routed to the "pongs" queue
    public static PongMessage Handle(PingMessage message, ILogger logger)
    {
        logger.LogInformation("Got ping #{Number}, sending pong", message.Number);
        return new PongMessage(message.Number);
    }
}
