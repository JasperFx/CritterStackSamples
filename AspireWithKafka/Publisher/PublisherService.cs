using Wolverine;

namespace AspireWithKafka.Publisher;

/// <summary>
/// Publishes an order every second. A hosted service has no message to cascade from, so this is
/// the one place the sample uses IMessageBus directly. IMessageBus is scoped, so it comes from a
/// scope of the service's own
/// </summary>
public class PublisherService(IServiceScopeFactory scopes, ILogger<PublisherService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();

        var orderNumber = 1;
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
            var order = new OrderPlaced(Guid.NewGuid(), $"PRODUCT-{orderNumber++}", 1);
            await bus.PublishAsync(order);
            logger.LogInformation("Published order {OrderId}", order.OrderId);
        }
    }
}
