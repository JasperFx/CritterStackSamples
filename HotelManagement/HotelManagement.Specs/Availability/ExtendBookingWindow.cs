using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Availability;

// Howard Dierking's examples for 'extend-booking-window' (domain-source/slices/extend-booking-window.md), one specification each
[BobcatFeature("ExtendBookingWindow")]
[BobcatSlice(SliceName = "ExtendBookingWindow")]
public class extend_booking_window_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Extends the window for a new week", Rule = "The window runs from the Monday of the tick's week to 180 days after it")]
    public async Task extends_the_window_for_a_new_week()
    {
        await WhenReceived(Specify<WeekElapsed>()
                    .With(x => x.OccurredAt, new DateOnly(2026, 10, 15)));

        ThenEvents(Specify<BookingWindowExtended>()
                    .With(x => x.WeekOf, new BookingWeek(new DateOnly(2026, 10, 12)))
                    .With(x => x.RequiredThrough, new DateOnly(2027, 4, 10)));
    }

    [BobcatSpec(Name = "A Monday tick names its own week", Rule = "The window runs from the Monday of the tick's week to 180 days after it")]
    public async Task a_monday_tick_names_its_own_week()
    {
        await WhenReceived(Specify<WeekElapsed>()
                    .With(x => x.OccurredAt, new DateOnly(2026, 10, 19)));

        ThenEvents(Specify<BookingWindowExtended>()
                    .With(x => x.WeekOf, new BookingWeek(new DateOnly(2026, 10, 19)))
                    .With(x => x.RequiredThrough, new DateOnly(2027, 4, 17)));
    }

    [BobcatSpec(Name = "Ignores a second tick in the same week", Rule = "A week is extended once: a repeated tick changes nothing")]
    public async Task ignores_a_second_tick_in_the_same_week()
    {
        await GivenHistory(WeekHistory.Extended(new DateOnly(2026, 10, 12)));

        await WhenReceived(Specify<WeekElapsed>()
                    .With(x => x.OccurredAt, new DateOnly(2026, 10, 16)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }
}
