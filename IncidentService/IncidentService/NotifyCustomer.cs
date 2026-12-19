using JasperFx.Core;
using Wolverine;

namespace IncidentService;

public record NotifyCustomer(Guid IncidentId, Guid CustomerId, string Text);

#region sample_email_gateway

/// <summary>
/// The way out of this service to the customer. The real one would call an email provider;
/// tests replace it with one that records what it was asked to send.
/// </summary>
public interface IEmailGateway
{
    /// <returns>False when the provider would not take the email</returns>
    Task<bool> SendAsync(Guid customerId, string text, CancellationToken token);
}

#endregion

public class LoggingEmailGateway(ILogger<LoggingEmailGateway> logger) : IEmailGateway
{
    public Task<bool> SendAsync(Guid customerId, string text, CancellationToken token)
    {
        logger.LogInformation("Email to customer {CustomerId}: {Text}", customerId, text);
        return Task.FromResult(true);
    }
}

#region sample_notify_customer_handler

public static class NotifyCustomerHandler
{
    // This handler uses the message bus itself, because what it sends depends on
    // the answer from the gateway
    public static async Task Handle(NotifyCustomer command, IEmailGateway gateway, IMessageBus bus,
        CancellationToken token)
    {
        var accepted = await gateway.SendAsync(command.CustomerId, command.Text, token);

        if (!accepted)
        {
            // Try again in an hour
            await bus.ScheduleAsync(command, 1.Hours());
        }
    }
}

#endregion
