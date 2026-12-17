using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Availability;

// Howard Dierking's examples for 'view-room-availability' (domain-source/slices/view-room-availability.md), one specification each
[BobcatFeature("GET /api/availability")]
[BobcatSlice(SliceName = "GET /api/availability")]
public class get_api_availability_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Offers a room when every requested night is available")]
    public async Task offers_a_room_when_every_requested_night_is_available()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, roomType: "double", capacity: 2, nightlyRate: 180.00m, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=double&capacity=2&checkIn=2026-09-10&checkOut=2026-09-12");

        ThenMatches(nights, Expect.InAnyOrder(Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2026, 9, 10))
                    .With(x => x.NightlyRate, 180.00m)
                    .With(x => x.IsAvailable, true),
                Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2026, 9, 11))
                    .With(x => x.NightlyRate, 180.00m)
                    .With(x => x.IsAvailable, true)));
    }

    [BobcatSpec(Name = "Excludes a room when a booking occupies one of the requested nights", Rule = "A booking occupies its nights up to, not including, its checkout day")]
    public async Task excludes_a_room_when_a_booking_occupies_one_of_the_requested_nights()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)),
                BookingHistory.Booked(roomNumber: 101, checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-09-11&checkOut=2026-09-13");

        ThenMatches(nights, Expect.NoItems());
    }

    [BobcatSpec(Name = "Offers a room from the day an existing booking checks out", Rule = "A booking occupies its nights up to, not including, its checkout day")]
    public async Task offers_a_room_from_the_day_an_existing_booking_checks_out()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)),
                BookingHistory.Booked(roomNumber: 101, checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-09-12&checkOut=2026-09-14");

        ThenMatches(nights, Expect.InAnyOrder(Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2026, 9, 12))
                    .With(x => x.IsAvailable, true),
                Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2026, 9, 13))
                    .With(x => x.IsAvailable, true)));
    }

    [BobcatSpec(Name = "Offers nothing when the whole stay runs past the seeded horizon", Rule = "A room qualifies when its free nights in the stay equal the nights asked for, counting only nights from today")]
    public async Task offers_nothing_when_the_whole_stay_runs_past_the_seeded_horizon()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2027-03-01&checkOut=2027-03-04");

        ThenMatches(nights, Expect.NoItems());
    }

    [BobcatSpec(Name = "Offers nothing when only part of the stay runs past the horizon", Rule = "A room qualifies when its free nights in the stay equal the nights asked for, counting only nights from today")]
    public async Task offers_nothing_when_only_part_of_the_stay_runs_past_the_horizon()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2027-02-20&checkOut=2027-02-24");

        ThenMatches(nights, Expect.NoItems());
    }

    [BobcatSpec(Name = "Offers nothing for dates that have already passed", Rule = "A room qualifies when its free nights in the stay equal the nights asked for, counting only nights from today")]
    public async Task offers_nothing_for_dates_that_have_already_passed()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-08-20&checkOut=2026-08-22");

        ThenMatches(nights, Expect.NoItems());
    }

    [BobcatSpec(Name = "Excludes a room that cannot seat the party", Rule = "A room qualifies when its type matches (Any matches every type) and it seats the party")]
    public async Task excludes_a_room_that_cannot_seat_the_party()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, roomType: "double", capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=4&checkIn=2026-09-10&checkOut=2026-09-12");

        ThenMatches(nights, Expect.NoItems());
    }

    [BobcatSpec(Name = "Excludes a room of a different type", Rule = "A room qualifies when its type matches (Any matches every type) and it seats the party")]
    public async Task excludes_a_room_of_a_different_type()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, roomType: "double", capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=suite&capacity=2&checkIn=2026-09-10&checkOut=2026-09-12");

        ThenMatches(nights, Expect.NoItems());
    }

    [BobcatSpec(Name = "Refuses a search whose check-out is the same day as check-in", Rule = "A stay is at least one night")]
    public async Task refuses_a_search_whose_check_out_is_the_same_day_as_check_in()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, roomType: "double", capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-09-10&checkOut=2026-09-10");

        await ThenRefused("invalid-stay-dates", "Check-out must be after check-in");
    }

    [BobcatSpec(Name = "Refuses a search whose check-out is before check-in", Rule = "A stay is at least one night")]
    public async Task refuses_a_search_whose_check_out_is_before_check_in()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, roomType: "double", capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-09-12&checkOut=2026-09-10");

        await ThenRefused("invalid-stay-dates", "Check-out must be after check-in");
    }

    [BobcatSpec(Name = "Offers rooms of every type when the search asks for Any", Rule = "A room qualifies when its type matches (Any matches every type) and it seats the party")]
    public async Task offers_rooms_of_every_type_when_the_search_asks_for_any()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, roomType: "Double", capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)),
                RoomHistory.Rolled(roomNumber: 201, roomType: "Suite", capacity: 4, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-09-10&checkOut=2026-09-11");

        ThenMatches(nights, Expect.InAnyOrder(Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2026, 9, 10))
                    .With(x => x.RoomType, "Double")
                    .With(x => x.IsAvailable, true),
                Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(201))
                    .With(x => x.Night, new DateOnly(2026, 9, 10))
                    .With(x => x.RoomType, "Suite")
                    .With(x => x.IsAvailable, true)));
    }

    [BobcatSpec(Name = "Offers only rooms of the named type when the search names one", Rule = "A room qualifies when its type matches (Any matches every type) and it seats the party")]
    public async Task offers_only_rooms_of_the_named_type_when_the_search_names_one()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, roomType: "Double", capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)),
                RoomHistory.Rolled(roomNumber: 201, roomType: "Suite", capacity: 4, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Suite&capacity=2&checkIn=2026-09-10&checkOut=2026-09-11");

        ThenMatches(nights, Expect.InAnyOrder(Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(201))
                    .With(x => x.Night, new DateOnly(2026, 9, 10))
                    .With(x => x.RoomType, "Suite")
                    .With(x => x.IsAvailable, true)));
    }

    [BobcatSpec(Name = "Refuses a search with no room type", Rule = "A search names a room type, or Any")]
    public async Task refuses_a_search_with_no_room_type()
    {
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?capacity=2&checkIn=2026-09-10&checkOut=2026-09-12");

        await ThenRefused("room-type-required", "Choose a room type, or Any");
    }

    [BobcatSpec(Name = "Offers a room for a stay whose last night is the rolled throughNight", Rule = "A room qualifies when its free nights in the stay equal the nights asked for, counting only nights from today")]
    public async Task offers_a_room_for_a_stay_whose_last_night_is_the_rolled_throughnight()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2027-02-20&checkOut=2027-02-22");

        ThenMatches(nights, Expect.InAnyOrder(Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2027, 2, 20))
                    .With(x => x.IsAvailable, true),
                Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2027, 2, 21))
                    .With(x => x.IsAvailable, true)));
    }

    [BobcatSpec(Name = "Offers nothing for nights a later roll moved the calendar past", Rule = "A room qualifies when its free nights in the stay equal the nights asked for, counting only nights from today")]
    public async Task offers_nothing_for_nights_a_later_roll_moved_the_calendar_past()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)),
                RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 9, 1), throughNight: new DateOnly(2027, 2, 28)));
        GivenTheDateIs(new DateOnly(2026, 8, 25));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-08-26&checkOut=2026-08-28");

        ThenMatches(nights, Expect.NoItems());
    }

    [BobcatSpec(Name = "Offers the nights an early checkout gave back", Rule = "A booking occupies its nights up to, not including, its checkout day")]
    public async Task offers_the_nights_an_early_checkout_gave_back()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)),
                BookingHistory.Booked(roomNumber: 101, checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 14)),
                BookingHistory.CheckedOut(roomNumber: 101, checkOut: new DateOnly(2026, 9, 14), checkedOutAt: new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero)));
        GivenTheDateIs(new DateOnly(2026, 9, 11));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-09-11&checkOut=2026-09-14");

        ThenMatches(nights, Expect.InAnyOrder(Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2026, 9, 11))
                    .With(x => x.IsAvailable, true),
                Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2026, 9, 12))
                    .With(x => x.IsAvailable, true),
                Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2026, 9, 13))
                    .With(x => x.IsAvailable, true)));
    }

    [BobcatSpec(Name = "Offers nothing for nights earlier this week that have passed", Rule = "A room qualifies when its free nights in the stay equal the nights asked for, counting only nights from today")]
    public async Task offers_nothing_for_nights_earlier_this_week_that_have_passed()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 9, 7), throughNight: new DateOnly(2027, 3, 6)));
        GivenTheDateIs(new DateOnly(2026, 9, 9));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-09-08&checkOut=2026-09-10");

        ThenMatches(nights, Expect.NoItems());
    }

    [BobcatSpec(Name = "Offers a stay starting today", Rule = "A room qualifies when its free nights in the stay equal the nights asked for, counting only nights from today")]
    public async Task offers_a_stay_starting_today()
    {
        await GivenHistory(RoomHistory.Rolled(roomNumber: 101, capacity: 2, fromNight: new DateOnly(2026, 9, 7), throughNight: new DateOnly(2027, 3, 6)));
        GivenTheDateIs(new DateOnly(2026, 9, 9));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does

        await AfterAsyncDaemonsCatchUpAsync();

        var nights = await WhenReading<AvailableNight[]>("/api/availability?roomType=Any&capacity=2&checkIn=2026-09-09&checkOut=2026-09-10");

        ThenMatches(nights, Expect.InAnyOrder(Specify<AvailableNight>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Night, new DateOnly(2026, 9, 9))
                    .With(x => x.IsAvailable, true)));
    }
}
