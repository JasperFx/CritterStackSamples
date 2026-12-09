namespace HotelManagement.Specs.Stays;

// slice: check_in. Three consistency branches: the booking by bookingId, the guest by email, the room by roomNumber.
// Knowing the booking's email is the guest's proof that the booking is theirs
[BobcatFeature("Check-in")]
[BobcatSlice(SliceType = typeof(CheckIn))]
public class check_in(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model
    private readonly Guid bk002 = Guid.CreateVersion7(); // "bk-002" in the model

    private Specified<RoomBooked> Booking(Guid bookingId, DateOnly checkIn, DateOnly checkOut)
        => Specify<RoomBooked>()
            .With(x => x.BookingId, bookingId)
            .With(x => x.RoomNumber, 101)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.CheckIn, checkIn)
            .With(x => x.CheckOut, checkOut);

    private static Registered Ada => new("ada@example.com", "Ada Lovelace", DateTimeOffset.UtcNow);

    [Fact]
    public async Task checks_in_a_guest_on_the_first_day_of_their_stay()
    {
        await GivenEvents(TheHotel, Booking(bk001, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12)), Ada);
        GivenToday(new DateOnly(2026, 9, 10));

        await WhenPosted(new CheckIn(bk001, "ada@example.com", 101));

        // checkedInAt is assigned by the system, so it is not compared
        ThenEvents(Specify<CheckedIn>()
            .With(x => x.BookingId, bk001)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.GuestName, "Ada Lovelace")
            .With(x => x.RoomNumber, 101)
            .With(x => x.CheckOut, new DateOnly(2026, 9, 12))
            .Tagged(new BookingId(bk001), new GuestEmail("ada@example.com")));
    }

    [Fact]
    public async Task checks_in_on_a_later_night_of_the_stay()
    {
        await GivenEvents(TheHotel, Booking(bk001, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12)), Ada);
        GivenToday(new DateOnly(2026, 9, 11));

        await WhenPosted(new CheckIn(bk001, "ada@example.com", 101));

        ThenEvents(Specify<CheckedIn>()
            .With(x => x.BookingId, bk001)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.GuestName, "Ada Lovelace")
            .With(x => x.RoomNumber, 101)
            .With(x => x.CheckOut, new DateOnly(2026, 9, 12)));
    }

    [Fact]
    public async Task refuses_a_booking_that_doesnt_exist()
    {
        var bk404 = Guid.CreateVersion7(); // "bk-404" in the model
        await GivenEvents(TheHotel, Ada);
        GivenToday(new DateOnly(2026, 9, 10));

        await WhenPosted(new CheckIn(bk404, "ada@example.com", 101));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "No booking matches that id and email"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_an_email_that_isnt_the_bookings()
    {
        await GivenEvents(TheHotel,
            Booking(bk001, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12)),
            Ada,
            new Registered("grace@example.com", "Grace Hopper", DateTimeOffset.UtcNow));
        GivenToday(new DateOnly(2026, 9, 10));

        await WhenPosted(new CheckIn(bk001, "grace@example.com", 101));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "No booking matches that id and email"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_second_check_in()
    {
        await GivenEvents(TheHotel,
            Booking(bk001, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12)),
            Ada,
            Specify<CheckedIn>().With(x => x.BookingId, bk001));
        GivenToday(new DateOnly(2026, 9, 10));

        await WhenPosted(new CheckIn(bk001, "ada@example.com", 101));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "This booking has already been checked in"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_check_in_before_the_stay_begins()
    {
        await GivenEvents(TheHotel, Booking(bk001, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12)), Ada);
        GivenToday(new DateOnly(2026, 9, 9));

        await WhenPosted(new CheckIn(bk001, "ada@example.com", 101));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Check-in opens on the first day of the stay"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_check_in_on_the_checkout_day()
    {
        await GivenEvents(TheHotel, Booking(bk001, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12)), Ada);
        GivenToday(new DateOnly(2026, 9, 12));

        await WhenPosted(new CheckIn(bk001, "ada@example.com", 101));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "This stay has already ended"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_room_number_that_isnt_the_bookings()
    {
        await GivenEvents(TheHotel, Booking(bk001, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12)), Ada);
        GivenToday(new DateOnly(2026, 9, 10));

        await WhenPosted(new CheckIn(bk001, "ada@example.com", 102));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "No booking matches that id and email"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_room_still_being_cleaned()
    {
        await GivenEvents(TheHotel,
            Booking(bk002, new DateOnly(2026, 9, 12), new DateOnly(2026, 9, 14)),
            Ada,
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101));
        GivenToday(new DateOnly(2026, 9, 12));

        await WhenPosted(new CheckIn(bk002, "ada@example.com", 101));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "This room is still being cleaned"));
        ThenNoEvents();
    }

    [Fact]
    public async Task checks_in_once_the_room_has_been_cleaned()
    {
        await GivenEvents(TheHotel,
            Booking(bk002, new DateOnly(2026, 9, 12), new DateOnly(2026, 9, 14)),
            Ada,
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101),
            Specify<RoomReadied>().With(x => x.RoomNumber, 101));
        GivenToday(new DateOnly(2026, 9, 12));

        await WhenPosted(new CheckIn(bk002, "ada@example.com", 101));

        ThenEvents(Specify<CheckedIn>()
            .With(x => x.BookingId, bk002)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.GuestName, "Ada Lovelace")
            .With(x => x.RoomNumber, 101)
            .With(x => x.CheckOut, new DateOnly(2026, 9, 14)));
    }

    // ---- Beyond the board's examples -------------------------------------------------------------------------

    [Fact]
    public async Task the_boundary_has_three_branches()
    {
        await GivenEvents(TheHotel, Booking(bk001, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12)), Ada);
        GivenToday(new DateOnly(2026, 9, 10));

        await WhenPosted(new CheckIn(bk001, "ada@example.com", 101));

        ThenTheConsistencyBoundaryIs(
            EventTagQuery.For(new BookingId(bk001)).AndEventsOfType<RoomBooked, CheckedIn>()
                .Or(new GuestEmail("ada@example.com")).AndEventsOfType<Registered>()
                .Or(new RoomNumber(101)).AndEventsOfType<CheckedOut, RoomReadied>());

        // Another guest leaving room 101 would make it need cleaning: that would have changed the answer
        ThenAConcurrentEventWouldConflict(Specify<CheckedOut>().With(x => x.RoomNumber, 101).Tagged(new RoomNumber(101)));
    }

    [Fact]
    public async Task checking_in_schedules_a_look_an_hour_after_checkout_time()
    {
        await GivenEvents(TheHotel, Booking(bk001, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12)), Ada);
        GivenToday(new DateOnly(2026, 9, 10));

        await WhenPosted(new CheckIn(bk001, "ada@example.com", 101));

        // The Check-out Automation's timer: Checked In is forwarded to it, and it schedules its own look at the row
        ThenMessageScheduled(new ReviewGuestRosterRow(bk001));
    }
}
