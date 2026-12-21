using HelpDesk.Messages;
using Wolverine;

namespace CustomerPortal;

/// <summary>
/// Stands in for customers. A hosted service has no message to cascade from, so this is the one
/// place the sample uses IMessageBus directly. IMessageBus is scoped, so it comes from a scope
/// of the service's own
/// </summary>
public class ProblemReporter(IServiceScopeFactory scopes, ILogger<ProblemReporter> logger) : BackgroundService
{
    private static readonly string[] Problems =
    [
        "The printer is on fire",
        "I can't log in",
        "The wifi keeps dropping",
        "My laptop won't start",
        "The projector shows everything in green"
    ];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();

        var number = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(5000, stoppingToken);

            var problem = new ReportProblem(Guid.NewGuid(), $"customer{++number}@example.com",
                Problems[number % Problems.Length]);

            await bus.PublishAsync(problem);
            logger.LogInformation("Reported: {Description}", problem.Description);
        }
    }
}
