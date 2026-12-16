using System.Collections.Concurrent;

namespace MassTransitWorkflows.Polling;

public record ExportStatus(Uri? Download);

public interface IReportingApi
{
    Task<ExportStatus> GetExportStatusAsync(string jobId, CancellationToken cancellation);
}

/// <summary>A reporting system whose exports take a while, in memory. The same fake as the Wolverine sample's</summary>
public class FakeReportingApi : IReportingApi
{
    // How many more times each job answers "not yet"
    public ConcurrentDictionary<string, int> NotReadyFor { get; } = new();

    public Task<ExportStatus> GetExportStatusAsync(string jobId, CancellationToken cancellation)
    {
        var remaining = NotReadyFor.AddOrUpdate(jobId, -1, (_, count) => count - 1);
        return Task.FromResult(new ExportStatus(remaining < 0 ? new Uri($"https://reports.example.com/{jobId}.csv") : null));
    }
}
