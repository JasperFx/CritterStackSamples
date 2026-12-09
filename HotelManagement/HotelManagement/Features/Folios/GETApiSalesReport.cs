using System;
using Wolverine;
using Wolverine.Http;
using Wolverine.Persistence;

namespace HotelManagement.Folios;

// Scaffolded by `wolverine scaffold` from the declared Event Model slice 'GET /api/sales-report'.
// It is yours now: the scaffold never writes to this class again.
public static class GETApiSalesReportEndpoint
{
    [WolverineGet("/api/sales-report/{id}")]
    public static SalesReport Get([Entity] SalesReport salesReport)
    {
        // A query changes no state. Shape the response here if it is not what was read
        return salesReport;
    }
}
