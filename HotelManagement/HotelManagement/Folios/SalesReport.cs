using Marten;
using Marten.Events.Projections;
using Wolverine.Http;

namespace HotelManagement.Folios;

/// <summary>What the hotel has taken in: one row, from every settled folio.</summary>
public class SalesReport
{
    public const string TheReport = "sales";

    public string Id { get; set; } = TheReport;
    public decimal TotalRevenue { get; set; }
    public int TransactionCount { get; set; }
    public decimal AverageBookingValue { get; set; }
}

/// <summary>Only settled folios count: a failed settlement took no payment, and a stay in progress hasn't been charged.</summary>
public class SalesReportProjection : MultiStreamProjection<SalesReport, string>
{
    public SalesReportProjection() => Identity<FolioSettled>(_ => SalesReport.TheReport);

    public void Apply(FolioSettled e, SalesReport report)
    {
        report.TotalRevenue += e.TotalCharges;
        report.TransactionCount++;
        report.AverageBookingValue = Math.Round(report.TotalRevenue / report.TransactionCount, 2, MidpointRounding.AwayFromZero);
    }
}

public static class SalesReportEndpoint
{
    [WolverineGet("/api/sales-report")]
    public static Task<SalesReport?> Get(IQuerySession session, CancellationToken cancellation)
        => session.LoadAsync<SalesReport>(SalesReport.TheReport, cancellation);
}
