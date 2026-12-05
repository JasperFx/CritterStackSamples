namespace AspireWithRabbitMq;

/// <summary>
/// Sent by the pinger through the "pings" exchange
/// </summary>
public record PingMessage(int Number);

/// <summary>
/// The ponger's reply, sent back through the "pongs" queue
/// </summary>
public record PongMessage(int Number);
