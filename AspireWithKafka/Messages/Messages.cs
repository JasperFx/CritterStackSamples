namespace AspireWithKafka;

/// <summary>
/// Published by the publisher to the "orders" Kafka topic
/// </summary>
public record OrderPlaced(Guid OrderId, string ProductCode, int Quantity);
