using JasperFx.Core;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.Runtime.Serialization.Encryption;
using Wolverine.Tracking;
using Wolverine.Transports.Tcp;

namespace FaultEventsAndEncryption.Tests;

[Collection(nameof(AppCollection))]
public class EncryptionTests(AppFixture fixture)
{
    private const string EncryptedContentType = "application/wolverine-encrypted+json";

    [Fact]
    public async Task a_payment_goes_over_tcp_encrypted_and_is_handled()
    {
        var session = await fixture.Host.TrackActivity()
            .IncludeExternalTransports()
            .Timeout(15.Seconds())
            .SendMessageAndWaitAsync(new PaymentDetails("4111-1111-1111-1111", 99.99m));

        // Sent to tcp://localhost:5590 with the encrypting serializer...
        var sent = session.Sent.Envelopes().Single(x => x.Message is PaymentDetails);
        sent.Destination!.Port.ShouldBe(5590);
        sent.ContentType.ShouldBe(EncryptedContentType);

        // ...and decrypted and handled on the way back in
        session.Executed.SingleMessage<PaymentDetails>().Amount.ShouldBe(99.99m);
    }

    [Fact]
    public async Task a_plain_order_is_not_encrypted()
    {
        var session = await fixture.Host.TrackActivity()
            .DoNotAssertOnExceptionsDetected()
            .Timeout(15.Seconds())
            .SendMessageAndWaitAsync(new OrderPlaced(Guid.NewGuid(), "SKU-4"));

        session.Sent.Envelopes().Single(x => x.Message is OrderPlaced).ContentType.ShouldBe("application/json");
    }

    [Fact]
    public async Task the_payments_listener_dead_letters_a_payment_that_arrives_unencrypted()
    {
        // A misconfigured (or forged) sender: no encryption at all
        using var sender = await Host.CreateDefaultBuilder()
            .UseWolverine(opts =>
            {
                opts.ServiceName = "PlaintextSender";
                opts.ApplicationAssembly = typeof(EncryptionTests).Assembly;
                opts.PublishMessage<PaymentDetails>().ToPort(5590);
            }).StartAsync();

        var session = await sender.TrackActivity()
            .AlsoTrack(fixture.Host)
            .IncludeExternalTransports()
            .DoNotAssertOnExceptionsDetected()
            .Timeout(15.Seconds())
            .SendMessageAndWaitAsync(new PaymentDetails("4111-1111-1111-1111", 10m));

        // It never reached PaymentDetailsHandler
        session.Executed.MessagesOf<PaymentDetails>().ShouldBeEmpty();

        // Dead lettered before any serializer read the plaintext body
        var deadLettered = session.AllRecordsInOrder(MessageEventType.MovedToErrorQueue).ShouldHaveSingleItem();
        deadLettered.Envelope.MessageType.ShouldBe(typeof(PaymentDetails).FullName);
        deadLettered.Exception.ShouldBeOfType<EncryptionPolicyViolationException>();
    }
}
