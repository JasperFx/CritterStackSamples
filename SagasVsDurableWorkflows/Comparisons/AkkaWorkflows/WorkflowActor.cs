using Akka.Actor;
using Akka.Persistence;

namespace AkkaWorkflows;

// What the three Akka.NET workflows share, and what Akka.NET doesn't provide for a saga out of the box. Each workflow
// instance is a persistent actor. Every message it takes is persisted to the journal with the time it was taken, then
// applied; applying returns the messages to send, which only go out when the message is new, not when the journal is
// replayed after a restart. The time is persisted because a replay happens later: a deadline worked out from "now"
// would move. Timers live in memory, so each workflow re-arms its own after a replay.

/// <summary>A message to send to one of the workflow's collaborators</summary>
public record Outgoing(IActorRef To, object Message);

/// <summary>Start, or replace, a timer of the workflow's that sends the workflow a message</summary>
public record StartTimer(string Key, object Message, TimeSpan Delay);

/// <summary>Publish the workflow's outcome on the event stream</summary>
public record Publish(object Event);

/// <summary>What goes in the journal: a message the workflow took, and when</summary>
public record Taken(object Message, DateTimeOffset At);

/// <summary>Asks a workflow for its state</summary>
public record GetState(Guid Id);

public abstract class WorkflowActor : ReceivePersistentActor, IWithTimers
{
    private readonly Dictionary<Type, Func<object, DateTimeOffset, IEnumerable<object>>> _steps = new();

    protected WorkflowActor() => Recover<Taken>(taken => _steps[taken.Message.GetType()](taken.Message, taken.At).ToArray());

    public ITimerScheduler Timers { get; set; } = null!;

    protected bool Finished { get; set; }

    protected DateTimeOffset Now => Context.System.Scheduler.Now;

    // A message to persist and apply. A finished workflow ignores it
    protected void Step<T>(Func<T, DateTimeOffset, IEnumerable<object>> apply) where T : notnull
    {
        _steps[typeof(T)] = (message, at) => apply((T)message, at);

        Command<T>(message =>
        {
            if (Finished) return;
            Persist(new Taken(message, Now), taken =>
            {
                foreach (var effect in apply(message, taken.At)) dispatch(effect);
                if (Finished) Timers.CancelAll();
            });
        });
    }

    protected void RecoveryDone(Action rearm) => Recover<RecoveryCompleted>(_ =>
    {
        if (!Finished) rearm();
    });

    protected void Arm(string key, object message, DateTimeOffset dueAt)
        => Timers.StartSingleTimer(key, message, dueAt > Now ? dueAt - Now : TimeSpan.Zero);

    private void dispatch(object effect)
    {
        switch (effect)
        {
            case Outgoing outgoing:
                outgoing.To.Tell(outgoing.Message, Self);
                break;
            case StartTimer timer:
                Timers.StartSingleTimer(timer.Key, timer.Message, timer.Delay);
                break;
            case Publish publish:
                Context.System.EventStream.Publish(publish.Event);
                break;
            default:
                Self.Tell(effect);
                break;
        }
    }
}

/// <summary>
/// Finds or creates the actor for a workflow instance by id, the job Cluster.Sharding does across a cluster. An actor
/// that finished keeps its journal, so a late message recreates it, it replays to "finished" and ignores the message
/// </summary>
public class WorkflowRegion : ReceiveActor
{
    public WorkflowRegion(Func<Guid, Props> props, Func<object, Guid?> idOf) => ReceiveAny(message =>
    {
        if (idOf(message) is not { } id)
        {
            Unhandled(message);
            return;
        }

        var name = id.ToString("N");
        var child = Context.Child(name);
        if (child.IsNobody()) child = Context.ActorOf(props(id), name);
        child.Forward(message);
    });

    public static IActorRef Start(ActorSystem system, string name, Func<Guid, Props> props, Func<object, Guid?> idOf)
        => system.ActorOf(Props.Create(() => new WorkflowRegion(props, idOf)), name);
}
