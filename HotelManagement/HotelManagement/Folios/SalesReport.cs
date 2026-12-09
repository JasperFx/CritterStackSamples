namespace HotelManagement.Folios;

/// <summary>What the hotel has taken in: one row, from every settled folio.</summary>
public class SalesReport
{
    public const string TheReport = "sales";

    public string Id { get; set; } = TheReport;
    public decimal TotalRevenue { get; set; }
    public int TransactionCount { get; set; }
    public decimal AverageBookingValue { get; set; }

    public void Apply(FolioSettled e)
    {
        // TODO: fold FolioSettled into the view
    }
}
