using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Folios;

[BobcatFeature("GET /api/sales-report")]
[BobcatSlice(SliceName = "GET /api/sales-report")]
public class get_api_sales_report_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Shows what the hotel has taken in")]
    public async Task shows_what_the_hotel_has_taken_in()
    {
        await GivenHistory(
            BookingHistory.Settled(bookingId: "bk-001", totalCharges: 360.00m),
            BookingHistory.Settled(bookingId: "bk-002", totalCharges: 180.00m));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does
        await AfterAsyncDaemonsCatchUpAsync();
        var report = await WhenReading<SalesReport>("/api/sales-report");

        ThenMatches(report, Specify<SalesReport>()
            .With(x => x.TotalRevenue, 540.00m)
            .With(x => x.TransactionCount, 2)
            .With(x => x.AverageBookingValue, 270.00m));
    }

    [BobcatSpec(Name = "Is not found before any folio is settled")]
    public async Task is_not_found_before_any_folio_is_settled()
    {
        await WhenReading<SalesReport>("/api/sales-report");

        ThenNotFound();
    }
}
