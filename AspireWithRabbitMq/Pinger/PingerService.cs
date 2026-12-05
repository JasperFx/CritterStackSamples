using Wolverine;

namespace AspireWithRabbitMq.Pinger;

/// <summary>
/// Sends a numbered ping every second. A hosted service has no message to cascade from, so this is
/// the one place the sample uses IMessageBus directly. IMessageBus is scoped, so it comes from a
/// scope of the service's own
/// </summary>
public class PingerService(IServiceScopeFactory scopes, ILogger<PingerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();

        var number = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
            await bus.SendAsync(new PingMessage(++number));
            logger.LogInformation("Sent ping #{Number}", number);
        }
    }
}
