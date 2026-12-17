using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Folios;

// Howard Dierking's examples for 'view-sales-report' (domain-source/slices/view-sales-report.md), one specification each
[BobcatFeature("SalesReport")]
[BobcatSlice(SliceType = typeof(SalesReport))]
public class sales_report_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Reports a settled folio")]
    public async Task reports_a_settled_folio()
    {
        await GivenHistory(BookingHistory.Settled(bookingId: "bk-001", totalCharges: 360.00m));


        await ThenReadModel<SalesReport>("all", Specify<SalesReport>()
                    .With(x => x.TotalRevenue, 360.00m)
                    .With(x => x.TransactionCount, 1)
                    .With(x => x.AverageBookingValue, 360.00m));
    }

    [BobcatSpec(Name = "Totals and averages every settled folio", Rule = "The average is total revenue over settled folios, rounded to the cent")]
    public async Task totals_and_averages_every_settled_folio()
    {
        await GivenHistory(BookingHistory.Settled(bookingId: "bk-001", totalCharges: 360.00m),
                BookingHistory.Settled(bookingId: "bk-002", totalCharges: 180.00m),
                BookingHistory.Settled(bookingId: "bk-003", totalCharges: 100.00m));


        await ThenReadModel<SalesReport>("all", Specify<SalesReport>()
                    .With(x => x.TotalRevenue, 640.00m)
                    .With(x => x.TransactionCount, 3)
                    .With(x => x.AverageBookingValue, 213.33m));
    }

    [BobcatSpec(Name = "Counts a failed settlement as no revenue", Rule = "Only settled folios count")]
    public async Task counts_a_failed_settlement_as_no_revenue()
    {
        await GivenHistory(BookingHistory.SettlementFailed(bookingId: "bk-001", reason: "Card declined"));


        await ThenNoReadModel<SalesReport>();
    }

    [BobcatSpec(Name = "Reports nothing before any folio is settled")]
    public async Task reports_nothing_before_any_folio_is_settled()
    {

        await ThenNoReadModel<SalesReport>();
    }
}
