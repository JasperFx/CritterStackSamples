using Marten;
using Marten.AspNetCore;
using Wolverine.Http;

namespace HotelManagement.Folios;

public static class SalesReportEndpoint
{
    // 404 until the first folio is settled: there is nothing to report
    [WolverineGet("/api/sales-report")]
    public static StreamOne<SalesReport> Get(IQuerySession session)
        => new(session.Query<SalesReport>().Where(x => x.Id == SalesReport.TheReport));
}
