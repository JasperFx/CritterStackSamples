namespace HotelManagement.Specs.Availability;

// slice: extend_booking_window. A weekly clock outside the domain ticks; the window runs 180 days past the week's Monday
[BobcatFeature("Extend Booking Window")]
[BobcatSlice(SliceType = typeof(ExtendBookingWindow))]
public class extend_booking_window(AppFixture fixture) : HotelSpec(fixture)
{
    [Fact]
    public async Task extends_the_window_for_a_new_week()
    {
        await WhenReceived(new WeekElapsed(new DateOnly(2026, 10, 15)));

        // The tick is translated into the command, and the command's decision appends the event
        ThenMessageSent(new ExtendBookingWindow(new DateOnly(2026, 10, 12)));
        ThenCaused(Specify<BookingWindowExtended>()
            .With(x => x.WeekOf, new DateOnly(2026, 10, 12))
            .With(x => x.RequiredThrough, new DateOnly(2027, 4, 10)));
    }

    [Fact]
    public async Task a_monday_tick_names_its_own_week()
    {
        await WhenReceived(new WeekElapsed(new DateOnly(2026, 10, 19)));

        ThenCaused(Specify<BookingWindowExtended>()
            .With(x => x.WeekOf, new DateOnly(2026, 10, 19))
            .With(x => x.RequiredThrough, new DateOnly(2027, 4, 17)));
    }

    [Fact]
    public async Task ignores_a_second_tick_in_the_same_week()
    {
        await GivenEvents(TheHotel, Specify<BookingWindowExtended>().With(x => x.WeekOf, new DateOnly(2026, 10, 12)));

        await WhenReceived(new WeekElapsed(new DateOnly(2026, 10, 16)));

        // A clock that delivers twice is normal for an external feed: nothing is emitted, and nothing fails
        ThenTheActSucceeded();
        ThenNothingIsAppended();
    }
}
