using JasperFx.Core;
using Wolverine.ErrorHandling;

namespace HotelManagement.Infrastructure;

// Jeremy, round 9: when Kafka refuses an integration event, retry 3 times, then pause that topic's sender.
// The durable outbox keeps the message, so it goes out once the sender resumes
public static class IntegrationDelivery
{
    public static void WhenKafkaRefuses(SendingFailurePolicies sending)
        => sending.OnException<Exception>()
            .RetryWithCooldown(100.Milliseconds(), 250.Milliseconds(), 500.Milliseconds())
            .Then.PauseSending(30.Seconds());
}
