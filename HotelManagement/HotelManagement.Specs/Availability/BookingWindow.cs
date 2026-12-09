namespace HotelManagement.Specs.Availability;

// slice: track_booking_window. One value: the latest week extended. It never moves backwards
[BobcatFeature("Track Booking Window")]
[BobcatSlice(SliceType = typeof(BookingWindow))]
public class track_booking_window(AppFixture fixture) : HotelSpec(fixture)
{
    [Fact]
    public async Task holds_the_week_that_was_extended()
    {
        await GivenEvents(TheHotel, new BookingWindowExtended(new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10)));

        await ThenReadModel<BookingWindow>(BookingWindow.TheWindow, Specify<BookingWindow>()
            .With(x => x.WeekOf, new DateOnly(2026, 10, 12))
            .With(x => x.RequiredThrough, new DateOnly(2027, 4, 10)));
    }

    [Fact]
    public async Task moves_forward_with_each_new_week()
    {
        await GivenEvents(TheHotel,
            new BookingWindowExtended(new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10)),
            new BookingWindowExtended(new DateOnly(2026, 10, 19), new DateOnly(2027, 4, 17)));

        await ThenReadModel<BookingWindow>(BookingWindow.TheWindow, Specify<BookingWindow>()
            .With(x => x.WeekOf, new DateOnly(2026, 10, 19))
            .With(x => x.RequiredThrough, new DateOnly(2027, 4, 17)));
    }

    [Fact]
    public async Task never_moves_backwards()
    {
        await GivenEvents(TheHotel,
            new BookingWindowExtended(new DateOnly(2026, 10, 19), new DateOnly(2027, 4, 17)),
            new BookingWindowExtended(new DateOnly(2026, 10, 12), new DateOnly(2027, 4, 10)));

        await ThenReadModel<BookingWindow>(BookingWindow.TheWindow, Specify<BookingWindow>()
            .With(x => x.WeekOf, new DateOnly(2026, 10, 19))
            .With(x => x.RequiredThrough, new DateOnly(2027, 4, 17)));
    }

    [Fact]
    public async Task no_window_before_the_first_week()
    {
        await ThenNoReadModel<BookingWindow>();
    }
}
