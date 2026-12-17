using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Availability;

// The weekly clock is not a Wolverine application: what it sends is raw JSON (Jeremy, round 1). This is the contract,
// read by the listener's own mapper and handled end to end (WhenReceivedRaw, wolverine#6688)
[BobcatFeature("ExtendBookingWindow contract")]
[BobcatSlice(SliceName = "ExtendBookingWindow")]
public class extend_booking_window_contract(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "The clock's tick arrives as raw JSON on week-elapsed")]
    public async Task the_clock_s_tick_arrives_as_raw_json_on_week_elapsed()
    {
        await WhenReceivedRaw("kafka://topic/week-elapsed", """{ "occurredAt": "2026-10-15" }""");

        ThenEvents(Specify<BookingWindowExtended>()
            .With(x => x.WeekOf, new BookingWeek(new DateOnly(2026, 10, 12)))
            .With(x => x.RequiredThrough, new DateOnly(2027, 4, 10)));
    }
}
