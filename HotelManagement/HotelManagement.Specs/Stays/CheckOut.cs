namespace HotelManagement.Specs.Stays;

// slice: check_out. A guest checks out at any time during the stay, early included
[BobcatFeature("Check Out")]
[BobcatSlice(SliceType = typeof(CheckOut))]
public class check_out(AppFixture fixture) : HotelSpec(fixture)
{
    private readonly Guid bk001 = Guid.CreateVersion7(); // "bk-001" in the model

    private Specified<RoomBooked> Booking(DateOnly checkOut)
        => Specify<RoomBooked>()
            .With(x => x.BookingId, bk001)
            .With(x => x.RoomNumber, 101)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.CheckIn, new DateOnly(2026, 9, 10))
            .With(x => x.CheckOut, checkOut);

    private Specified<CheckedIn> Arrived(DateOnly checkOut)
        => Specify<CheckedIn>()
            .With(x => x.BookingId, bk001)
            .With(x => x.Email, "ada@example.com")
            .With(x => x.RoomNumber, 101)
            .With(x => x.CheckOut, checkOut);

    [Fact]
    public async Task checks_out_a_guest_on_their_check_out_day()
    {
        await GivenEvents(TheHotel, Booking(new DateOnly(2026, 9, 12)), Arrived(new DateOnly(2026, 9, 12)));
        GivenNow(new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero));

        await WhenPosted(new CheckOut(bk001, "ada@example.com"));

        ThenEvents(new CheckedOut(bk001, 101, "ada@example.com", new DateOnly(2026, 9, 12), new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task checks_out_a_guest_before_their_stay_ends()
    {
        await GivenEvents(TheHotel, Booking(new DateOnly(2026, 9, 14)), Arrived(new DateOnly(2026, 9, 14)));
        GivenNow(new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero));

        await WhenPosted(new CheckOut(bk001, "ada@example.com"));

        ThenEvents(new CheckedOut(bk001, 101, "ada@example.com", new DateOnly(2026, 9, 14), new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task refuses_a_booking_that_doesnt_exist()
    {
        var bk404 = Guid.CreateVersion7(); // "bk-404" in the model

        await WhenPosted(new CheckOut(bk404, "ada@example.com"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "No booking matches that id and email"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_an_email_that_isnt_the_bookings()
    {
        await GivenEvents(TheHotel, Booking(new DateOnly(2026, 9, 12)), Arrived(new DateOnly(2026, 9, 12)));

        await WhenPosted(new CheckOut(bk001, "grace@example.com"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "No booking matches that id and email"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_booking_that_hasnt_been_checked_in()
    {
        await GivenEvents(TheHotel, Booking(new DateOnly(2026, 9, 12)));

        await WhenPosted(new CheckOut(bk001, "ada@example.com"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "This booking has not been checked in"));
        ThenNoEvents();
    }

    [Fact]
    public async Task refuses_a_booking_already_checked_out()
    {
        await GivenEvents(TheHotel,
            Booking(new DateOnly(2026, 9, 12)),
            Arrived(new DateOnly(2026, 9, 12)),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.Email, "ada@example.com"));

        await WhenPosted(new CheckOut(bk001, "ada@example.com"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "This booking has already been checked out"));
        ThenNoEvents();
    }

    // ---- Beyond the board's examples: checkout sets off the Folio Settler, then the Folio Mailer ---------------

    [Fact]
    public async Task checking_out_settles_the_folio_and_emails_it_to_the_guest()
    {
        await GivenEvents(TheHotel,
            new RoomBooked(bk001, 101, "ada@example.com", new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12), "tok-visa-4242",
                180.00m, 360.00m, 270.00m, "auth-001", DateTimeOffset.UtcNow),
            Arrived(new DateOnly(2026, 9, 12)).With(x => x.GuestName, "Ada Lovelace"));
        GivenNow(new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero));
        GivenTheEmailGatewayAccepts("msg-001");

        await WhenPosted(new CheckOut(bk001, "ada@example.com"));

        ThenCaused(
            Specify<FolioSettled>().With(x => x.BookingId, bk001).With(x => x.TotalCharges, 360.00m).With(x => x.ChargedAmount, 90.00m),
            Specify<FolioSent>().With(x => x.BookingId, bk001).With(x => x.MessageId, "msg-001"));
        ThenTheHoldWasCaptured(270.00m, "auth-001");
        ThenTheCardWasCharged(90.00m, "tok-visa-4242");
        ThenOneEmailWasSent("ada@example.com", bk001);
    }
}
