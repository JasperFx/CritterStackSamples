using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Availability;

[BobcatFeature("GET /api/booking-window")]
[BobcatSlice(SliceName = "GET /api/booking-window")]
public class get_api_booking_window_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Shows the latest week extended")]
    public async Task shows_the_latest_week_extended()
    {
        await GivenHistory(WeekHistory.Extended(new DateOnly(2026, 10, 12)), WeekHistory.Extended(new DateOnly(2026, 10, 19)));

        var window = await WhenReading<BookingWindow>("/api/booking-window");

        ThenMatches(window, Specify<BookingWindow>()
            .With(x => x.WeekOf, new DateOnly(2026, 10, 19))
            .With(x => x.RequiredThrough, new DateOnly(2027, 4, 17)));
    }

    [BobcatSpec(Name = "Is not found before the first week")]
    public async Task is_not_found_before_the_first_week()
    {
        await WhenReading<BookingWindow>("/api/booking-window");

        ThenNotFound();
    }
}
