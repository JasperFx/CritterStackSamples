using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Folios;

[BobcatFeature("GET /api/folios/{bookingId}")]
[BobcatSlice(SliceName = "GET /api/folios/{bookingId}")]
public class get_api_folios_booking_id_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    // Book Room's Location header points here (#56 item 7)
    [BobcatSpec(Name = "Shows a booking's folio")]
    public async Task shows_a_booking_s_folio()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", nightlyRate: 180.00m));

        var folio = await WhenReading<Folio>("/api/folios/{bookingId}", Ids.Booking("bk-001").Value);

        ThenMatches(folio, Specify<Folio>()
            .With(x => x.NightsCharged, 2)
            .With(x => x.TotalCharges, 360.00m)
            .With(x => x.HoldAmount, 270.00m)
            .With(x => x.Status, "Booked"));
    }

    [BobcatSpec(Name = "Is not found for a booking that doesn't exist")]
    public async Task is_not_found_for_a_booking_that_doesn_t_exist()
    {
        await WhenReading<Folio>("/api/folios/{bookingId}", Ids.Booking("bk-404").Value);

        ThenNotFound();
    }
}
