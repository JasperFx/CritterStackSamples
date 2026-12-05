using Bobcat;
using EventSourcedSagas.Fulfillment;
using JasperFx.Events.Projections;

namespace EventSourcedSagas.Specs;

// Wolverine registers each event-sourced saga as an Inline snapshot, written in the same transaction as its events, so
// loading the saga for each message is one cheap read and CritterWatch's saga explorer can search it.

// "An event-sourced saga is kept as an Inline snapshot": run on Marten, Polecat and Fisher by the classes in StoreParity.cs
public abstract class an_inline_snapshot(FulfillmentServices services) : EventSourcedSagaSpec(services)
{
    [BobcatSpec(typeof(StartOrderFulfillment))]
    public async Task the_snapshot_is_written_with_the_events_and_the_saga_explorer_can_search_it()
    {
        await WhenReceived(new StartOrderFulfillment(OrderFulfillmentId, CustomerId, 100m));

        await ThenTheSagaIsKeptAs<OrderFulfillment>(ProjectionLifecycle.Inline);
        await ThenTheSagaSnapshot<OrderFulfillment>(OrderFulfillmentId, Specify<OrderFulfillment>()
            .With(x => x.TotalAmount, 100m)
            .With(x => x.Version, 1));
        await ThenTheSagaExplorerShows<OrderFulfillment>(OrderFulfillmentId, Specify<OrderFulfillment>()
            .With(x => x.CustomerId, CustomerId));
        ThenTheSagaExplorerCanSearch<OrderFulfillment>();
    }
}
