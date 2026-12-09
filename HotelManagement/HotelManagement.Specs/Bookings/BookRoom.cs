namespace HotelManagement.Specs.Bookings;

// slice: book_room. A guest books a room for [checkIn, checkOut) and 75% of the stay's cost is held on the card.
// Two consistency branches: the room's history by roomNumber, the guest's registration by email. The refusals are
// checked in the model's order, and every example states today, so the order can't change an answer. An example with
// no gateway reply is one that never reaches the gateway, and says so
[BobcatFeature("Book Room")]
[BobcatSlice(SliceType = typeof(BookRoom))]
public class book_room(AppFixture fixture) : HotelSpec(fixture)
{
    private static Specified<RoomAdded> Room101 => Specify<RoomAdded>().With(x => x.RoomNumber, 101).With(x => x.RoomType, "Double");
    private static Specified<Registered> TheGuest => Specify<Registered>().With(x => x.Email, "guest@example.com");

    [Fact]
    public async Task books_a_room_and_holds_75_percent_of_the_stays_cost_on_the_card()
    {
        await GivenEvents(TheHotel, Room101.With(x => x.NightlyRate, 180.00m), TheGuest);
        GivenThePaymentGatewayApprovesTheHold("auth-001");
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(new BookRoom("guest@example.com", 101, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 12), "tok-visa-4242"));

        // bookingId ("bk-001" in the model) and bookedAt are assigned by the system, so they are not compared
        ThenEvents(Specify<RoomBooked>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.Email, "guest@example.com")
            .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
            .With(x => x.CheckOut, new DateOnly(2026, 8, 12))
            .With(x => x.CardToken, "tok-visa-4242")
            .With(x => x.NightlyRate, 180.00m)
            .With(x => x.TotalCost, 360.00m)
            .With(x => x.HoldAmount, 270.00m)
            .With(x => x.AuthorizationId, "auth-001"));
        ThenAHoldWasRequested(270.00m, "tok-visa-4242");
    }

    [Fact]
    public async Task rejects_booking_when_an_existing_booking_overlaps_the_dates()
    {
        await GivenEvents(TheHotel, Room101, TheGuest,
            Specify<RoomBooked>().With(x => x.RoomNumber, 101)
                .With(x => x.CheckIn, new DateOnly(2026, 8, 10)).With(x => x.CheckOut, new DateOnly(2026, 8, 14)));
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>().With(x => x.Email, "guest@example.com").With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2026, 8, 12)).With(x => x.CheckOut, new DateOnly(2026, 8, 16)));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Room is not available for the requested dates"));
        ThenNoEvents();
        ThenNoHoldWasRequested();
    }

    [Fact]
    public async Task allows_booking_when_the_overlapping_booking_was_already_checked_out()
    {
        var bk001 = Guid.CreateVersion7(); // "bk-001" in the model
        await GivenEvents(TheHotel, Room101, TheGuest,
            Specify<RoomBooked>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101)
                .With(x => x.CheckIn, new DateOnly(2026, 8, 10)).With(x => x.CheckOut, new DateOnly(2026, 8, 14)),
            Specify<CheckedOut>().With(x => x.BookingId, bk001).With(x => x.RoomNumber, 101)
                .With(x => x.CheckedOutAt, new DateTimeOffset(2026, 8, 11, 9, 30, 0, TimeSpan.Zero)));
        GivenThePaymentGatewayApprovesTheHold("auth-002");
        GivenToday(new DateOnly(2026, 8, 11));

        await WhenPosted(Specify<BookRoom>().With(x => x.Email, "guest@example.com").With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2026, 8, 12)).With(x => x.CheckOut, new DateOnly(2026, 8, 16)));

        ThenEvents(Specify<RoomBooked>().With(x => x.RoomNumber, 101).With(x => x.Email, "guest@example.com"));
    }

    [Fact]
    public async Task rejects_a_booking_whose_check_out_is_the_same_day_as_check_in()
    {
        await GivenEvents(TheHotel, Room101, TheGuest);
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>().With(x => x.Email, "guest@example.com").With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2026, 9, 10)).With(x => x.CheckOut, new DateOnly(2026, 9, 10)));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Check-out must be after check-in"));
        ThenNoEvents();
        ThenNoHoldWasRequested();
    }

    [Fact]
    public async Task rejects_a_booking_whose_check_out_is_before_check_in()
    {
        await GivenEvents(TheHotel, Room101, TheGuest);
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>().With(x => x.Email, "guest@example.com").With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2026, 9, 12)).With(x => x.CheckOut, new DateOnly(2026, 9, 10)));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Check-out must be after check-in"));
        ThenNoEvents();
        ThenNoHoldWasRequested();
    }

    [Fact]
    public async Task rejects_a_booking_for_a_room_that_was_never_added()
    {
        await GivenEvents(TheHotel, TheGuest);
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>().With(x => x.Email, "guest@example.com").With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2026, 8, 10)).With(x => x.CheckOut, new DateOnly(2026, 8, 12)));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "No room with that number exists"));
        ThenNoEvents();
        ThenNoHoldWasRequested();
    }

    [Fact]
    public async Task rejects_a_booking_for_a_guest_who_was_never_registered()
    {
        await GivenEvents(TheHotel, Room101);
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>().With(x => x.Email, "guest@example.com").With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2026, 8, 10)).With(x => x.CheckOut, new DateOnly(2026, 8, 12)));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "No guest is registered with that email"));
        ThenNoEvents();
        ThenNoHoldWasRequested();
    }

    [Fact]
    public async Task allows_a_booking_that_arrives_on_another_bookings_checkout_day()
    {
        await GivenEvents(TheHotel, Room101, TheGuest,
            Specify<RoomBooked>().With(x => x.RoomNumber, 101)
                .With(x => x.CheckIn, new DateOnly(2026, 8, 10)).With(x => x.CheckOut, new DateOnly(2026, 8, 14)));
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>().With(x => x.Email, "guest@example.com").With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2026, 8, 14)).With(x => x.CheckOut, new DateOnly(2026, 8, 16)));

        ThenEvents(Specify<RoomBooked>().With(x => x.RoomNumber, 101).With(x => x.Email, "guest@example.com")
            .With(x => x.CheckIn, new DateOnly(2026, 8, 14)).With(x => x.CheckOut, new DateOnly(2026, 8, 16)));
    }

    [Fact]
    public async Task allows_a_booking_of_another_room_for_overlapping_dates()
    {
        await GivenEvents(TheHotel,
            Room101,
            Specify<RoomAdded>().With(x => x.RoomNumber, 102).With(x => x.RoomType, "Double"),
            TheGuest,
            Specify<RoomBooked>().With(x => x.RoomNumber, 101)
                .With(x => x.CheckIn, new DateOnly(2026, 8, 10)).With(x => x.CheckOut, new DateOnly(2026, 8, 14)));
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>().With(x => x.Email, "guest@example.com").With(x => x.RoomNumber, 102)
            .With(x => x.CheckIn, new DateOnly(2026, 8, 12)).With(x => x.CheckOut, new DateOnly(2026, 8, 16)));

        ThenEvents(Specify<RoomBooked>().With(x => x.RoomNumber, 102).With(x => x.Email, "guest@example.com")
            .With(x => x.CheckIn, new DateOnly(2026, 8, 12)).With(x => x.CheckOut, new DateOnly(2026, 8, 16)));
    }

    [Fact]
    public async Task refuses_a_booking_when_the_card_is_declined()
    {
        await GivenEvents(TheHotel, Room101.With(x => x.NightlyRate, 180.00m), TheGuest);
        GivenThePaymentGatewayDeclinesTheHold();
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(new BookRoom("guest@example.com", 101, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 12), "tok-visa-4242"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "The card was declined"));
        ThenNoEvents();
    }

    [Fact]
    public async Task rounds_the_hold_to_the_cent()
    {
        await GivenEvents(TheHotel, Room101.With(x => x.NightlyRate, 99.99m), TheGuest);
        GivenThePaymentGatewayApprovesTheHold("auth-003");
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(new BookRoom("guest@example.com", 101, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 11), "tok-visa-4242"));

        ThenEvents(Specify<RoomBooked>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.TotalCost, 99.99m)
            .With(x => x.HoldAmount, 74.99m)
            .With(x => x.AuthorizationId, "auth-003"));
    }

    [Fact]
    public async Task refuses_a_stay_that_starts_in_the_past()
    {
        await GivenEvents(TheHotel, Room101.With(x => x.NightlyRate, 180.00m), TheGuest);
        GivenToday(new DateOnly(2026, 8, 11));

        await WhenPosted(new BookRoom("guest@example.com", 101, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 12), "tok-visa-4242"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Past nights can't be booked"));
        ThenNoEvents();
        ThenNoHoldWasRequested();
    }

    [Fact]
    public async Task books_a_stay_that_starts_today()
    {
        await GivenEvents(TheHotel, Room101.With(x => x.NightlyRate, 180.00m), TheGuest);
        GivenToday(new DateOnly(2026, 8, 10));
        GivenThePaymentGatewayApprovesTheHold("auth-004");

        await WhenPosted(new BookRoom("guest@example.com", 101, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 12), "tok-visa-4242"));

        ThenEvents(Specify<RoomBooked>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
            .With(x => x.CheckOut, new DateOnly(2026, 8, 12))
            .With(x => x.AuthorizationId, "auth-004"));
    }

    [Fact]
    public async Task refuses_a_stay_that_ends_more_than_180_days_out()
    {
        await GivenEvents(TheHotel, Room101.With(x => x.NightlyRate, 180.00m), TheGuest);
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(new BookRoom("guest@example.com", 101, new DateOnly(2027, 1, 27), new DateOnly(2027, 1, 29), "tok-visa-4242"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Bookings can be made up to 180 days ahead"));
        ThenNoEvents();
        ThenNoHoldWasRequested();
    }

    [Fact]
    public async Task books_a_stay_that_ends_exactly_180_days_out()
    {
        await GivenEvents(TheHotel, Room101.With(x => x.NightlyRate, 180.00m), TheGuest);
        GivenToday(new DateOnly(2026, 8, 1));
        GivenThePaymentGatewayApprovesTheHold("auth-004");

        await WhenPosted(new BookRoom("guest@example.com", 101, new DateOnly(2027, 1, 26), new DateOnly(2027, 1, 28), "tok-visa-4242"));

        ThenEvents(Specify<RoomBooked>()
            .With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2027, 1, 26))
            .With(x => x.CheckOut, new DateOnly(2027, 1, 28))
            .With(x => x.AuthorizationId, "auth-004"));
    }

    // ---- Beyond the board's examples -------------------------------------------------------------------------

    [Fact]
    public async Task the_boundary_is_the_rooms_history_and_the_guests_registration()
    {
        await GivenEvents(TheHotel, Room101.With(x => x.NightlyRate, 180.00m), TheGuest);
        GivenToday(new DateOnly(2026, 8, 1));

        await WhenPosted(new BookRoom("guest@example.com", 101, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 12), "tok-visa-4242"));

        ThenTheConsistencyBoundaryIs(
            EventTagQuery.For(new RoomNumber(101)).AndEventsOfType<RoomAdded, RoomBooked, CheckedOut>()
                .Or(new GuestEmail("guest@example.com")).AndEventsOfType<Registered>());

        // Another booking of this room would have changed the answer; one of another room would not
        ThenAConcurrentEventWouldConflict(Specify<RoomBooked>().With(x => x.RoomNumber, 101).Tagged(new RoomNumber(101)));
        ThenAConcurrentEventWouldNotConflict(Specify<RoomBooked>().With(x => x.RoomNumber, 102).Tagged(new RoomNumber(102)));
    }

    [Fact]
    public async Task a_room_taken_while_the_card_is_held_is_refused_and_the_hold_is_voided()
    {
        await GivenEvents(TheHotel, Room101.With(x => x.NightlyRate, 180.00m), TheGuest);
        GivenThePaymentGatewayApprovesTheHold("auth-005");
        GivenToday(new DateOnly(2026, 8, 1));

        // Somebody else books the same room between this decision's read and its write
        WhileActing(concurrently: Specify<RoomBooked>().With(x => x.RoomNumber, 101)
            .With(x => x.CheckIn, new DateOnly(2026, 8, 9)).With(x => x.CheckOut, new DateOnly(2026, 8, 11)));

        await WhenPosted(new BookRoom("guest@example.com", 101, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 12), "tok-visa-4242"));

        await ThenRefusedWithProblem(Specify<ProblemDetails>().With(x => x.Detail, "Room is not available for the requested dates"));
        ThenNoEvents();
        ThenTheHoldWasVoided("auth-005");
    }
}
