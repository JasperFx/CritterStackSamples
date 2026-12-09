namespace HotelManagement.Specs.Folios;

// slice: view_sales_report. One row from every settled folio; only settled folios count
[BobcatFeature("View Sales Report")]
[BobcatSlice(SliceType = typeof(SalesReport))]
public class view_sales_report(AppFixture fixture) : HotelSpec(fixture)
{
    [Fact]
    public async Task reports_a_settled_folio()
    {
        await GivenEvents(TheHotel, Specify<FolioSettled>().With(x => x.TotalCharges, 360.00m));

        await ThenReadModel<SalesReport>(SalesReport.TheReport, Specify<SalesReport>()
            .With(x => x.TotalRevenue, 360.00m)
            .With(x => x.TransactionCount, 1)
            .With(x => x.AverageBookingValue, 360.00m));
    }

    [Fact]
    public async Task totals_and_averages_every_settled_folio()
    {
        await GivenEvents(TheHotel,
            Specify<FolioSettled>().With(x => x.TotalCharges, 360.00m),
            Specify<FolioSettled>().With(x => x.TotalCharges, 180.00m),
            Specify<FolioSettled>().With(x => x.TotalCharges, 100.00m));

        await ThenReadModel<SalesReport>(SalesReport.TheReport, Specify<SalesReport>()
            .With(x => x.TotalRevenue, 640.00m)
            .With(x => x.TransactionCount, 3)
            .With(x => x.AverageBookingValue, 213.33m));
    }

    [Fact]
    public async Task counts_a_failed_settlement_as_no_revenue()
    {
        await GivenEvents(TheHotel, Specify<FolioSettlementFailed>().With(x => x.Reason, "Card declined"));

        await ThenNoReadModel<SalesReport>();
    }

    [Fact]
    public async Task reports_nothing_before_any_folio_is_settled()
    {
        await ThenNoReadModel<SalesReport>();
    }

    // ---- Beyond the board's examples -------------------------------------------------------------------------

    [Fact]
    public async Task the_manager_reads_the_report()
    {
        await GivenEvents(TheHotel, Specify<FolioSettled>().With(x => x.TotalCharges, 360.00m));

        var report = await WhenReading<SalesReport>("/api/sales-report");

        ThenMatches(report, Specify<SalesReport>().With(x => x.TotalRevenue, 360.00m).With(x => x.TransactionCount, 1));
    }
}
