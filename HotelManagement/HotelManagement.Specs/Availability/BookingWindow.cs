using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Availability;

// Howard Dierking's examples for 'track-booking-window' (domain-source/slices/track-booking-window.md), one specification each
[BobcatFeature("BookingWindow")]
[BobcatSlice(SliceType = typeof(BookingWindow))]
public class booking_window_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Holds the week that was extended")]
    public async Task holds_the_week_that_was_extended()
    {
        await GivenHistory(WeekHistory.Extended(new DateOnly(2026, 10, 12), requiredThrough: new DateOnly(2027, 4, 10)));


        await ThenReadModel<BookingWindow>("current", Specify<BookingWindow>()
                    .With(x => x.WeekOf, new DateOnly(2026, 10, 12))
                    .With(x => x.RequiredThrough, new DateOnly(2027, 4, 10)));
    }

    [BobcatSpec(Name = "Moves forward with each new week", Rule = "The booking window never moves backwards")]
    public async Task moves_forward_with_each_new_week()
    {
        await GivenHistory(WeekHistory.Extended(new DateOnly(2026, 10, 12), requiredThrough: new DateOnly(2027, 4, 10)),
                WeekHistory.Extended(new DateOnly(2026, 10, 19), requiredThrough: new DateOnly(2027, 4, 17)));


        await ThenReadModel<BookingWindow>("current", Specify<BookingWindow>()
                    .With(x => x.WeekOf, new DateOnly(2026, 10, 19))
                    .With(x => x.RequiredThrough, new DateOnly(2027, 4, 17)));
    }

    [BobcatSpec(Name = "Never moves backwards", Rule = "The booking window never moves backwards")]
    public async Task never_moves_backwards()
    {
        await GivenHistory(WeekHistory.Extended(new DateOnly(2026, 10, 19), requiredThrough: new DateOnly(2027, 4, 17)),
                WeekHistory.Extended(new DateOnly(2026, 10, 12), requiredThrough: new DateOnly(2027, 4, 10)));


        await ThenReadModel<BookingWindow>("current", Specify<BookingWindow>()
                    .With(x => x.WeekOf, new DateOnly(2026, 10, 19))
                    .With(x => x.RequiredThrough, new DateOnly(2027, 4, 17)));
    }

    [BobcatSpec(Name = "No window before the first week")]
    public async Task no_window_before_the_first_week()
    {

        await ThenNoReadModel<BookingWindow>();
    }
}
