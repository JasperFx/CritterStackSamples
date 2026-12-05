namespace Messages;

// What crosses the wire between the RetailClient and the Orders service. Everything else (the credit check,
// the saga's internal commands) stays inside Orders

/// <summary>Command: the retail client asks the Orders service to place an order. Request/reply</summary>
public record PlaceOrder(string OrderId, string CustomerId, decimal Amount);

/// <summary>The reply to <see cref="PlaceOrder"/>: the order is recorded, and its credit check has started</summary>
public record OrderAccepted(string OrderId);

/// <summary>Integration event, published to the order-management.orders-placed fanout exchange</summary>
public record OrderPlaced(string OrderId, string CustomerId, decimal Amount);

/// <summary>Integration events, published to the order-management.order-outcomes fanout exchange</summary>
public record OrderApproved(string OrderId);

public record OrderRejected(string OrderId, string Reason);
