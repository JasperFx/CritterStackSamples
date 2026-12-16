using Akka.Actor;
using Akka.TestKit;

namespace AkkaWorkflows.Tests;

/// <summary>
/// Akka.NET's TestKit: a real actor system per test, with the in-memory journal and the TestScheduler, so a test moves
/// time with Advance(). The actors run on their own threads, so a test asks them for their state, waiting until it's
/// as expected, rather than waiting for the system to go quiet
/// </summary>
public abstract class WorkflowTestKit() : Akka.TestKit.Xunit.TestKit("""
    akka.loglevel = WARNING
    akka.scheduler.implementation = "Akka.TestKit.TestScheduler, Akka.TestKit"
    akka.persistence.journal.plugin = "akka.persistence.journal.inmem"
    akka.persistence.snapshot-store.plugin = "akka.persistence.snapshot-store.inmem"
    """)
{
    protected TestScheduler Clock => (TestScheduler)Sys.Scheduler;

    protected Task<T> StateOf<T>(IActorRef region, Guid id) => region.Ask<T>(new GetState(id), TimeSpan.FromSeconds(3));

    /// <summary>Keep asking until the assertion passes</summary>
    protected Task Eventually(Func<Task> assertion) => AwaitAssertAsync(assertion, TimeSpan.FromSeconds(5));

    protected Task Eventually(Action assertion) => AwaitAssertAsync(assertion, TimeSpan.FromSeconds(5));

    /// <summary>Subscribe a probe to a workflow outcome on the event stream</summary>
    protected TestProbe Outcomes(params Type[] types)
    {
        var probe = CreateTestProbe();
        foreach (var type in types) Sys.EventStream.Subscribe(probe.Ref, type);
        return probe;
    }
}
