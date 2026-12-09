namespace HotelManagement.Specs.Rooms;

// slice: view_cleaning_schedule. One cleaning job per booking, for its room on the guest's checkout date
[BobcatFeature("View Cleaning Schedule")]
[BobcatSlice(SliceType = typeof(CleaningSchedule))]
public class view_cleaning_schedule(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model
    private readonly Guid bk002 = Guid.CreateVersion7(); // "bk-002" in the model

    [Fact]
    public async Task schedules_a_job_when_a_room_is_booked()
    {
        await GivenEvents(TheHotel,
            Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101).With(x => x.CheckOut, new DateOnly(2026, 9, 12)));

        await ThenReadModel<CleaningSchedule>(bk001, Specify<CleaningSchedule>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12))
            .With(x => x.CleaningStatus, "Scheduled"));
    }

    [Fact]
    public async Task needs_cleaning_once_the_guest_checks_out()
    {
        await GivenEvents(TheHotel,
            Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101).With(x => x.CheckOut, new DateOnly(2026, 9, 12)),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101));

        await ThenReadModel<CleaningSchedule>(bk001, Specify<CleaningSchedule>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12))
            .With(x => x.CleaningStatus, "Needs cleaning"));
    }

    [Fact]
    public async Task clean_once_the_room_is_readied()
    {
        await GivenEvents(TheHotel,
            Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101).With(x => x.CheckOut, new DateOnly(2026, 9, 12)),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101),
            Specify<RoomReadied>().With(x => x.RoomNumber, 101));

        await ThenReadModel<CleaningSchedule>(bk001, Specify<CleaningSchedule>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12))
            .With(x => x.CleaningStatus, "Clean"));
    }

    [Fact]
    public async Task readying_doesnt_clean_a_job_whose_guest_hasnt_left()
    {
        await GivenEvents(TheHotel,
            Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101),
            Specify<RoomReadied>().With(x => x.RoomNumber, 101));

        await ThenReadModel<CleaningSchedule>(bk001, Specify<CleaningSchedule>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.CleaningStatus, "Scheduled"));
    }

    [Fact]
    public async Task two_bookings_of_a_room_are_two_jobs()
    {
        await GivenEvents(TheHotel,
            Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101).With(x => x.CheckOut, new DateOnly(2026, 9, 12)),
            Specify<RoomBooked>().With(x => x.BookingId, bk002).With(x => x.RoomNumber, 101).With(x => x.CheckOut, new DateOnly(2026, 9, 15)));

        await ThenDocuments<CleaningSchedule>(
            Specify<CleaningSchedule>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101)
                .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12)).With(x => x.CleaningStatus, "Scheduled"),
            Specify<CleaningSchedule>().With(x => x.BookingId, bk002).With(x => x.RoomNumber, 101)
                .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 15)).With(x => x.CleaningStatus, "Scheduled"));
    }

    // ---- Beyond the board's examples -------------------------------------------------------------------------

    [Fact]
    public async Task the_maintenance_ui_lists_jobs_by_checkout_date_then_room()
    {
        await GivenEvents(TheHotel,
            Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 205).With(x => x.CheckOut, new DateOnly(2026, 9, 12)),
            Specify<RoomBooked>().With(x => x.BookingId, bk002).With(x => x.RoomNumber, 101).With(x => x.CheckOut, new DateOnly(2026, 9, 15)),
            Specify<RoomBooked>().With(x => x.RoomNumber, 101).With(x => x.CheckOut, new DateOnly(2026, 9, 12)));

        var jobs = await WhenReading<CleaningJobs>("/api/cleaning-schedule");

        ThenMatches(jobs, Specify<CleaningJobs>().With(x => x.Jobs, Expect.Exactly(
            Specify<CleaningSchedule>().With(x => x.RoomNumber, 101).With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12)),
            Specify<CleaningSchedule>().With(x => x.RoomNumber, 205).With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12)),
            Specify<CleaningSchedule>().With(x => x.RoomNumber, 101).With(x => x.GuestCheckOut, new DateOnly(2026, 9, 15)))));
    }
}
