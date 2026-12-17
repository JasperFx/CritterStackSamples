using Marten.Events.Projections;

namespace HotelManagement.Folios;

// Only settled folios count: a failed settlement has taken no payment yet
public class SalesReportProjection : MultiStreamProjection<SalesReport, string>
{
    public SalesReportProjection()
    {
        Identity<FolioSettled>(_ => SalesReport.TheReport);
    }

    public void Apply(FolioSettled e, SalesReport report)
    {
        report.TotalRevenue += e.TotalCharges;
        report.TransactionCount++;
        // TODO: assumed midpoint rounding away from zero, as for the hold; confirm
        report.AverageBookingValue = Math.Round(report.TotalRevenue / report.TransactionCount, 2, MidpointRounding.AwayFromZero);
    }
}
