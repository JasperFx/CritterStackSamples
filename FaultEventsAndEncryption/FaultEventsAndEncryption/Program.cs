using FaultEventsAndEncryption;
using JasperFx;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Http;
using Wolverine.Runtime.Serialization.Encryption;
using Wolverine.Transports.Tcp;

var builder = WebApplication.CreateBuilder(args);

var keyId = builder.Configuration["Encryption:KeyId"]!;
var key = Convert.FromBase64String(builder.Configuration["Encryption:Key"]
                                   ?? throw new InvalidOperationException("No Encryption:Key configured"));
var paymentsPort = builder.Configuration.GetValue("Payments:Port", 5590);

builder.Host.UseWolverine(opts =>
{
    // ---- Fault events ----

    // 1. Global opt-in. Every message that ends up in the dead letter queue publishes
    //    a Fault<T>, with the exception message and stack trace in it
    opts.PublishFaultEvents();

    // 2. Per-type opt-out for a chatty, non-actionable message type
    opts.Policies.ForMessagesOfType<HighVolumeChatter>().DoNotPublishFault();

    // 3. Make an InvalidOperationException terminal, so a failing message goes
    //    to the dead letter queue (and publishes its fault) on the first attempt
    opts.Policies.OnException<InvalidOperationException>().MoveToErrorQueue();

    // ---- Encryption ----

    // Register the AES-256-GCM encrypting serializer next to the default JSON one,
    // without making it the default
    opts.RegisterEncryptionSerializer(new InMemoryKeyProvider(keyId, new Dictionary<string, byte[]> { [keyId] = key }));

    // Encrypt only the sensitive message type. This also encrypts Fault<PaymentDetails>,
    // and refuses either one if it arrives unencrypted
    opts.Policies.ForMessagesOfType<PaymentDetails>().Encrypt();

    // PaymentDetails leaves the process over TCP, here to this application's own listener
    // standing in for a payments service, so the encrypted bytes really go over a wire
    opts.PublishMessage<PaymentDetails>().ToPort(paymentsPort);

    // Receive-side enforcement for the whole listener: anything that arrives here
    // unencrypted goes to the dead letter queue before any serializer sees it
    opts.ListenAtPort(paymentsPort).RequireEncryption();

    // Everything else is handled in this process, through local queues
});

builder.Services.AddSingleton<FaultLog>();
builder.Services.AddWolverineHttp();

var app = builder.Build();

app.MapWolverineEndpoints(opts =>
{
    // Each route hands the request body straight to Wolverine as a message (202 Accepted)
    opts.SendMessage<OrderPlaced>("/orders");
    opts.SendMessage<PaymentDetails>("/payments");
    opts.SendMessage<HighVolumeChatter>("/chatter");
});

return await app.RunJasperFxCommands(args);

public partial class Program;
