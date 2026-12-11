using Wolverine.Http;
using Wolverine.Http.Marten;
using Wolverine.Marten;
using Wolverine.Persistence;

namespace NativeAotOrders.Orders;

public static class OrderQueries
{
    [WolverineGet("/orders/{id}")]
    public static Order Get([ReadAggregate] Order order) => order;

    [WolverineGet("/shipments/{id}")]
    public static ShipmentNotice GetShipment([Entity] ShipmentNotice notice) => notice;
}
