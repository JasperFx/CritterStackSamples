using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using NativeAotOrders.Orders;
using Wolverine.Http;

namespace NativeAotOrders;

/// <summary>
/// Every type that crosses a JSON boundary: HTTP bodies, Marten documents and events, Wolverine messages.
/// System.Text.Json's source generator writes the serializers at compile time, so the native binary needs no
/// reflection over these types. A type left out fails at runtime, not at publish.
/// </summary>
[JsonSerializable(typeof(PlaceOrder))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(OrderPlaced))]
[JsonSerializable(typeof(OrderShipped))]
[JsonSerializable(typeof(NotifyCustomer))]
[JsonSerializable(typeof(ShipmentNotice))]
[JsonSerializable(typeof(CreationResponse<Guid>))]
[JsonSerializable(typeof(AcceptResponse))]
[JsonSerializable(typeof(ProblemDetails))]
// ProblemDetails.Extensions is a dictionary of object. The "errors" a Validate method's messages become
// is a string[], and the serializer has to be told about it
[JsonSerializable(typeof(string[]))]
internal partial class OrdersJsonContext : JsonSerializerContext;
