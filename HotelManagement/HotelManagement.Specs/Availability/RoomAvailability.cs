namespace HotelManagement.Specs.Availability;

// slice: view_room_availability. One row per room per night; a room qualifies when every requested night on or after
// today has an available row. The rule most easily written backwards, so most of these examples guard it
[BobcatFeature("View Room Availability")]
[BobcatSlice(SliceType = typeof(RoomAvailability))]
public class view_room_availability(AppFixture fixture) : HotelSpec(fixture)
{
    private const string Search = "/api/availability?roomType={roomType}&capacity={capacity}&checkIn={checkIn}&checkOut={checkOut}";

    private static readonly DateOnly SeededFrom = new(2026, 8, 25);
    private static readonly DateOnly SeededThrough = new(2027, 2, 21);

    private static Specified<AvailabilityRolled> Rolled(int room, string roomType = "", int capacity = 2)
        => Specify<AvailabilityRolled>()
            .With(x => x.RoomNumber, room)
            .With(x => x.RoomType, roomType)
            .With(x => x.Capacity, capacity)
            .With(x => x.FromNight, SeededFrom)
            .With(x => x.ThroughNight, SeededThrough);

    [Fact]
    public async Task offers_a_room_when_every_requested_night_is_available()
    {
        await GivenEvents(TheHotel, Rolled(101, "double").With(x => x.NightlyRate, 180.00m));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "double", 2, "2026-09-10", "2026-09-12");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.InAnyOrder(
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2026, 9, 10))
                .With(x => x.NightlyRate, 180.00m).With(x => x.IsAvailable, true),
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2026, 9, 11))
                .With(x => x.NightlyRate, 180.00m).With(x => x.IsAvailable, true))));
    }

    [Fact]
    public async Task excludes_a_room_when_a_booking_occupies_one_of_the_requested_nights()
    {
        await GivenEvents(TheHotel,
            Rolled(101),
            Specify<RoomBooked>().With(x => x.RoomNumber, 101)
                .With(x => x.CheckIn, new DateOnly(2026, 9, 10)).With(x => x.CheckOut, new DateOnly(2026, 9, 12)));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-09-11", "2026-09-13");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.NoItems()));
    }

    [Fact]
    public async Task offers_a_room_from_the_day_an_existing_booking_checks_out()
    {
        await GivenEvents(TheHotel,
            Rolled(101),
            Specify<RoomBooked>().With(x => x.RoomNumber, 101)
                .With(x => x.CheckIn, new DateOnly(2026, 9, 10)).With(x => x.CheckOut, new DateOnly(2026, 9, 12)));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-09-12", "2026-09-14");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.InAnyOrder(
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2026, 9, 12)).With(x => x.IsAvailable, true),
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2026, 9, 13)).With(x => x.IsAvailable, true))));
    }

    [Fact]
    public async Task offers_nothing_when_the_whole_stay_runs_past_the_seeded_horizon()
    {
        await GivenEvents(TheHotel, Rolled(101));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2027-03-01", "2027-03-04");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.NoItems()));
    }

    [Fact]
    public async Task offers_nothing_when_only_part_of_the_stay_runs_past_the_horizon()
    {
        await GivenEvents(TheHotel, Rolled(101));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2027-02-20", "2027-02-24");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.NoItems()));
    }

    [Fact]
    public async Task offers_nothing_for_dates_that_have_already_passed()
    {
        await GivenEvents(TheHotel, Rolled(101));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-08-20", "2026-08-22");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.NoItems()));
    }

    [Fact]
    public async Task excludes_a_room_that_cannot_seat_the_party()
    {
        await GivenEvents(TheHotel, Rolled(101, "double", capacity: 2));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 4, "2026-09-10", "2026-09-12");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.NoItems()));
    }

    [Fact]
    public async Task excludes_a_room_of_a_different_type()
    {
        await GivenEvents(TheHotel, Rolled(101, "double"));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "suite", 2, "2026-09-10", "2026-09-12");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.NoItems()));
    }

    [Fact]
    public async Task refuses_a_search_whose_check_out_is_the_same_day_as_check_in()
    {
        await GivenEvents(TheHotel, Rolled(101, "double"));
        GivenToday(new DateOnly(2026, 8, 25));

        await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-09-10", "2026-09-10");

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Check-out must be after check-in"));
    }

    [Fact]
    public async Task refuses_a_search_whose_check_out_is_before_check_in()
    {
        await GivenEvents(TheHotel, Rolled(101, "double"));
        GivenToday(new DateOnly(2026, 8, 25));

        await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-09-12", "2026-09-10");

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Check-out must be after check-in"));
    }

    [Fact]
    public async Task offers_rooms_of_every_type_when_the_search_asks_for_any()
    {
        await GivenEvents(TheHotel, Rolled(101, "Double", capacity: 2), Rolled(201, "Suite", capacity: 4));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-09-10", "2026-09-11");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.InAnyOrder(
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2026, 9, 10))
                .With(x => x.RoomType, "Double").With(x => x.IsAvailable, true),
            Specify<RoomAvailability>().With(x => x.RoomNumber, 201).With(x => x.Night, new DateOnly(2026, 9, 10))
                .With(x => x.RoomType, "Suite").With(x => x.IsAvailable, true))));
    }

    [Fact]
    public async Task offers_only_rooms_of_the_named_type_when_the_search_names_one()
    {
        await GivenEvents(TheHotel, Rolled(101, "Double", capacity: 2), Rolled(201, "Suite", capacity: 4));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Suite", 2, "2026-09-10", "2026-09-11");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.InAnyOrder(
            Specify<RoomAvailability>().With(x => x.RoomNumber, 201).With(x => x.Night, new DateOnly(2026, 9, 10))
                .With(x => x.RoomType, "Suite").With(x => x.IsAvailable, true))));
    }

    [Fact]
    public async Task refuses_a_search_with_no_room_type()
    {
        GivenToday(new DateOnly(2026, 8, 25));

        await WhenReading<AvailableRooms>("/api/availability?capacity={capacity}&checkIn={checkIn}&checkOut={checkOut}", 2, "2026-09-10", "2026-09-12");

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Choose a room type, or Any"));
    }

    [Fact]
    public async Task offers_a_room_for_a_stay_whose_last_night_is_the_rolled_throughnight()
    {
        await GivenEvents(TheHotel, Rolled(101));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2027-02-20", "2027-02-22");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.InAnyOrder(
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2027, 2, 20)).With(x => x.IsAvailable, true),
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2027, 2, 21)).With(x => x.IsAvailable, true))));
    }

    [Fact]
    public async Task offers_nothing_for_nights_a_later_roll_moved_the_calendar_past()
    {
        await GivenEvents(TheHotel,
            Rolled(101),
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101).With(x => x.Capacity, 2)
                .With(x => x.FromNight, new DateOnly(2026, 9, 1)).With(x => x.ThroughNight, new DateOnly(2027, 2, 28)));
        GivenToday(new DateOnly(2026, 8, 25));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-08-26", "2026-08-28");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.NoItems()));
    }

    [Fact]
    public async Task offers_the_nights_an_early_checkout_gave_back()
    {
        await GivenEvents(TheHotel,
            Rolled(101),
            Specify<RoomBooked>().With(x => x.RoomNumber, 101)
                .With(x => x.CheckIn, new DateOnly(2026, 9, 10)).With(x => x.CheckOut, new DateOnly(2026, 9, 14)),
            Specify<CheckedOut>().With(x => x.RoomNumber, 101)
                .With(x => x.CheckOut, new DateOnly(2026, 9, 14))
                .With(x => x.CheckedOutAt, new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero)));
        GivenToday(new DateOnly(2026, 9, 11));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-09-11", "2026-09-14");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.InAnyOrder(
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2026, 9, 11)).With(x => x.IsAvailable, true),
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2026, 9, 12)).With(x => x.IsAvailable, true),
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2026, 9, 13)).With(x => x.IsAvailable, true))));
    }

    [Fact]
    public async Task offers_nothing_for_nights_earlier_this_week_that_have_passed()
    {
        await GivenEvents(TheHotel,
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101).With(x => x.Capacity, 2)
                .With(x => x.FromNight, new DateOnly(2026, 9, 7)).With(x => x.ThroughNight, new DateOnly(2027, 3, 6)));
        GivenToday(new DateOnly(2026, 9, 9));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-09-08", "2026-09-10");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.NoItems()));
    }

    [Fact]
    public async Task offers_a_stay_starting_today()
    {
        await GivenEvents(TheHotel,
            Specify<AvailabilityRolled>().With(x => x.RoomNumber, 101).With(x => x.Capacity, 2)
                .With(x => x.FromNight, new DateOnly(2026, 9, 7)).With(x => x.ThroughNight, new DateOnly(2027, 3, 6)));
        GivenToday(new DateOnly(2026, 9, 9));

        var rooms = await WhenReading<AvailableRooms>(Search, "Any", 2, "2026-09-09", "2026-09-10");

        ThenMatches(rooms, Specify<AvailableRooms>().With(x => x.Nights, Expect.InAnyOrder(
            Specify<RoomAvailability>().With(x => x.RoomNumber, 101).With(x => x.Night, new DateOnly(2026, 9, 9)).With(x => x.IsAvailable, true))));
    }
}
