namespace HotelManagement.Folios;

// A single row, built from every settled folio
public class SalesReport
{
    public const string TheReport = "all";

    public string Id { get; set; } = TheReport;
    public decimal TotalRevenue { get; set; }
    public int TransactionCount { get; set; }
    public decimal AverageBookingValue { get; set; }
}
