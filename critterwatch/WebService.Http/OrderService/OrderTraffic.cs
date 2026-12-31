using System.Net.Http.Json;

namespace OrderService;

/// <summary>
/// #621 — steady traffic against the Orders API so CritterWatch's per-route Rate / p95 / 5xx columns have something to
/// show as soon as the sample is up: place an order, add an item, read it back, ship it, about once a second.
/// A real service gets its traffic from its callers; this exists only for the sample.
/// </summary>
public class OrderTraffic(HttpClient http, ILogger<OrderTraffic> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let the service finish starting (Marten schema, the console registration) before the first request.
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        var count = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                count++;
                var placed = await http.PostAsJsonAsync("/orders", new PlaceOrder($"customer-{count % 7}", ["widget"]), stoppingToken);
                var location = placed.Headers.Location?.ToString();
                if (location is not null)
                {
                    await http.PostAsJsonAsync($"{location}/items", new AddItem("gadget"), stoppingToken);
                    await http.GetAsync(location, stoppingToken);
                    await http.PostAsync($"{location}/ship", null, stoppingToken);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogDebug(e, "Sample traffic request failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }
}
