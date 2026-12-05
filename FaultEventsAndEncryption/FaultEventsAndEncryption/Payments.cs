using Wolverine;

namespace FaultEventsAndEncryption;

// The sensitive message type. Program.cs encrypts it (and its Fault<T>) on the way out,
// and refuses it if it ever arrives unencrypted
public record PaymentDetails(string CardNumber, decimal Amount);

public class PaymentDeclinedException(string message) : InvalidOperationException(message);

public static class PaymentDetailsHandler
{
    public const decimal Limit = 10_000m;

    public static void Handle(PaymentDetails payment, ILogger logger)
    {
        // Careful: an exception message lands in Fault<T>.Exception.Message, so
        // keep the card number out of it
        if (payment.Amount > Limit) throw new PaymentDeclinedException($"{payment.Amount} is over the limit");

        logger.LogInformation("Payment received: {Amount} on card ending {Last4}", payment.Amount, payment.CardNumber[^4..]);
    }
}

// Fault<PaymentDetails> is encrypted like PaymentDetails is, because of the Encrypt() pairing
public static class PaymentDetailsFaultHandler
{
    public static void Handle(Fault<PaymentDetails> fault, FaultLog log, ILogger logger)
    {
        logger.LogWarning("Payment of {Amount} failed: {ExceptionType}", fault.Message.Amount, fault.Exception.Type);
        log.Record(new FaultRecord(nameof(PaymentDetails), fault.Message.CardNumber[^4..], fault.Exception.Type, true));
    }
}
