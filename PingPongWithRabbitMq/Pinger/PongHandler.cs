namespace Pinger;

// Wolverine finds this handler by convention: a public class whose name ends in
// "Handler", with a method named Handle that takes the message first
public static class PongHandler
{
    // Handler methods can be static or instance methods. Wolverine passes in
    // an ILogger for the message type
    public static void Handle(PongMessage message, ILogger logger)
    {
        logger.LogInformation("Got pong #{Number}", message.Number);
    }
}
