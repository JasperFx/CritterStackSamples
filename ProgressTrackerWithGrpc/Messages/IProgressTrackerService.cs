using System.ServiceModel;
using ProtoBuf;
using ProtoBuf.Grpc;

namespace ProgressTrackerWithGrpc.Messages;

/// <summary>
///     A job-progress tracker. The one server-streaming RPC takes a job description and yields a
///     <see cref="JobProgress" /> per completed step, until the job finishes or the caller cancels. Like
///     GreeterCodeFirstGrpc, the server registers this interface with <c>IncludeCodeFirstContract&lt;T&gt;()</c>
///     and Wolverine generates its implementation, so this project needs nothing from Wolverine.
/// </summary>
[ServiceContract]
public interface IProgressTrackerService
{
    IAsyncEnumerable<JobProgress> RunJob(RunJobRequest request, CallContext context = default);
}

[ProtoContract]
public class RunJobRequest
{
    [ProtoMember(1)] public string JobName { get; set; } = string.Empty;
    [ProtoMember(2)] public int Steps { get; set; }
    [ProtoMember(3)] public int StepDelayMs { get; set; }
}

[ProtoContract]
public class JobProgress
{
    [ProtoMember(1)] public int Step { get; set; }
    [ProtoMember(2)] public int TotalSteps { get; set; }
    [ProtoMember(3)] public int PercentComplete { get; set; }
    [ProtoMember(4)] public string Message { get; set; } = string.Empty;
}
