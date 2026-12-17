using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Stays;

// Howard Dierking's examples for 'hotel-proximity-translator' (domain-source/slices/hotel-proximity-translator.md), one specification each
[BobcatFeature("HotelProximityTranslator")]
[BobcatSlice(SliceName = "HotelProximityTranslator")]
public class hotel_proximity_translator_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Records a checked-in guest leaving the hotel")]
    public async Task records_a_checked_in_guest_leaving_the_hotel()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com"));

        await WhenReceived(Specify<PositionUpdated>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.Latitude, 47.6300)
                    .With(x => x.Longitude, -122.3400)
                    .With(x => x.Timestamp, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));

        ThenEvents(Specify<GuestLeftHotel>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.DepartedAt, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));
    }

    [BobcatSpec(Name = "Ignores a guest already away", Rule = "Only a change in where a checked-in guest is gets recorded")]
    public async Task ignores_a_guest_already_away()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com"),
                GuestHistory.Left(email: "ada@example.com"));

        await WhenReceived(Specify<PositionUpdated>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.Latitude, 47.6300)
                    .With(x => x.Longitude, -122.3400)
                    .With(x => x.Timestamp, new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Records a guest coming back")]
    public async Task records_a_guest_coming_back()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com"),
                GuestHistory.Left(email: "ada@example.com"));

        await WhenReceived(Specify<PositionUpdated>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.Latitude, 47.6205)
                    .With(x => x.Longitude, -122.3490)
                    .With(x => x.Timestamp, new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));

        ThenEvents(Specify<GuestArrivedAtHotel>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.ArrivedAt, new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));
    }

    [BobcatSpec(Name = "Ignores a guest already at the hotel", Rule = "Only a change in where a checked-in guest is gets recorded")]
    public async Task ignores_a_guest_already_at_the_hotel()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com"));

        await WhenReceived(Specify<PositionUpdated>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.Latitude, 47.6205)
                    .With(x => x.Longitude, -122.3490)
                    .With(x => x.Timestamp, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Ignores a guest who isn't checked in", Rule = "Only a change in where a checked-in guest is gets recorded")]
    public async Task ignores_a_guest_who_isn_t_checked_in()
    {
        await WhenReceived(Specify<PositionUpdated>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.Latitude, 47.6300)
                    .With(x => x.Longitude, -122.3400)
                    .With(x => x.Timestamp, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "Ignores a guest who has checked out", Rule = "Only a change in where a checked-in guest is gets recorded")]
    public async Task ignores_a_guest_who_has_checked_out()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com"),
                BookingHistory.CheckedOut(bookingId: "bk-001", email: "ada@example.com"));

        await WhenReceived(Specify<PositionUpdated>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.Latitude, 47.6300)
                    .With(x => x.Longitude, -122.3400)
                    .With(x => x.Timestamp, new DateTimeOffset(2026, 9, 11, 14, 30, 0, TimeSpan.Zero)));

        ThenTheActSucceeded();
        ThenNoEvents();
    }

    [BobcatSpec(Name = "A new check-in starts the guest at the hotel", Rule = "Checking in starts the guest at the hotel")]
    public async Task a_new_check_in_starts_the_guest_at_the_hotel()
    {
        await GivenHistory(BookingHistory.CheckedIn(bookingId: "bk-001", email: "ada@example.com"),
                GuestHistory.Left(email: "ada@example.com"),
                BookingHistory.CheckedOut(bookingId: "bk-001", email: "ada@example.com"),
                BookingHistory.CheckedIn(bookingId: "bk-002", email: "ada@example.com"));

        await WhenReceived(Specify<PositionUpdated>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.Latitude, 47.6300)
                    .With(x => x.Longitude, -122.3400)
                    .With(x => x.Timestamp, new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));

        ThenEvents(Specify<GuestLeftHotel>()
                    .With(x => x.Email, new GuestEmail("ada@example.com"))
                    .With(x => x.DepartedAt, new DateTimeOffset(2026, 9, 11, 18, 5, 0, TimeSpan.Zero)));
    }
}
