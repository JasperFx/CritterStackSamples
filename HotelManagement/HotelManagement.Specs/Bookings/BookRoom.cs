using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Bookings;

// Howard Dierking's examples for 'book-room' (domain-source/slices/book-room.md), one specification each
[BobcatFeature("BookRoom")]
[BobcatSlice(SliceType = typeof(BookRoom))]
public class book_room_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Books a room and holds 75% of the stay's cost on the card", Rule = "A booking is accepted only once the card holds 75% of the stay's cost, rounded to the cent")]
    public async Task books_a_room_and_holds_75_of_the_stay_s_cost_on_the_card()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, nightlyRate: 180.00m),
                GuestHistory.Registered(email: "guest@example.com"));
        GivenTheHoldIsApproved("auth-001");
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 12))
                    .With(x => x.CardToken, "tok-visa-4242"), "/api/bookings");

        ThenEvents(Specify<RoomBooked>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 12))
                    .With(x => x.CardToken, "tok-visa-4242")
                    .With(x => x.NightlyRate, 180.00m)
                    .With(x => x.TotalCost, 360.00m)
                    .With(x => x.HoldAmount, 270.00m)
                    .With(x => x.AuthorizationId, "auth-001"));
        ThenMessageSent<RoomBookedV1>();
    }

    [BobcatSpec(Name = "Rejects booking when an existing booking overlaps the dates", Rule = "A room holds one booking a night; the checkout day is free, and a checked-out booking no longer blocks")]
    public async Task rejects_booking_when_an_existing_booking_overlaps_the_dates()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                GuestHistory.Registered(email: "guest@example.com"),
                BookingHistory.Booked(roomNumber: 101, checkIn: new DateOnly(2026, 8, 10), checkOut: new DateOnly(2026, 8, 14)));
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 12))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 16)), "/api/bookings");

        await ThenRefused("room-unavailable", "Room is not available for the requested dates");
        ThenThePaymentGatewayIsNeverAsked();
    }

    [BobcatSpec(Name = "Allows booking when the overlapping booking was already checked out", Rule = "A room holds one booking a night; the checkout day is free, and a checked-out booking no longer blocks")]
    public async Task allows_booking_when_the_overlapping_booking_was_already_checked_out()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                GuestHistory.Registered(email: "guest@example.com"),
                BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, checkIn: new DateOnly(2026, 8, 10), checkOut: new DateOnly(2026, 8, 14)),
                BookingHistory.CheckedOut(bookingId: "bk-001", roomNumber: 101, checkedOutAt: new DateTimeOffset(2026, 8, 11, 9, 30, 0, TimeSpan.Zero)));
        GivenTheHoldIsApproved("auth-002");
        GivenTheDateIs(new DateOnly(2026, 8, 11));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 12))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 16)), "/api/bookings");

        ThenEvents(Specify<RoomBooked>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Email, new GuestEmail("guest@example.com")));
        ThenMessageSent<RoomBookedV1>();
    }

    [BobcatSpec(Name = "Rejects a booking whose check-out is the same day as check-in", Rule = "A stay is at least one night, starts today or later and ends within 180 days")]
    public async Task rejects_a_booking_whose_check_out_is_the_same_day_as_check_in()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                GuestHistory.Registered(email: "guest@example.com"));
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 9, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 9, 10)), "/api/bookings");

        await ThenRefused("invalid-stay-dates", "Check-out must be after check-in");
        ThenThePaymentGatewayIsNeverAsked();
    }

    [BobcatSpec(Name = "Rejects a booking whose check-out is before check-in", Rule = "A stay is at least one night, starts today or later and ends within 180 days")]
    public async Task rejects_a_booking_whose_check_out_is_before_check_in()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                GuestHistory.Registered(email: "guest@example.com"));
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 9, 12))
                    .With(x => x.CheckOut, new DateOnly(2026, 9, 10)), "/api/bookings");

        await ThenRefused("invalid-stay-dates", "Check-out must be after check-in");
        ThenThePaymentGatewayIsNeverAsked();
    }

    [BobcatSpec(Name = "Rejects a booking for a room that was never added", Rule = "Only a room that was added can be booked, by a registered guest")]
    public async Task rejects_a_booking_for_a_room_that_was_never_added()
    {
        await GivenHistory(GuestHistory.Registered(email: "guest@example.com"));
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 12)), "/api/bookings");

        await ThenRefused("room-not-found", "No room with that number exists");
        ThenThePaymentGatewayIsNeverAsked();
    }

    [BobcatSpec(Name = "Rejects a booking for a guest who was never registered", Rule = "Only a room that was added can be booked, by a registered guest")]
    public async Task rejects_a_booking_for_a_guest_who_was_never_registered()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101));
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 12)), "/api/bookings");

        await ThenRefused("guest-not-registered", "No guest is registered with that email");
        ThenThePaymentGatewayIsNeverAsked();
    }

    [BobcatSpec(Name = "Allows a booking that arrives on another booking's checkout day", Rule = "A room holds one booking a night; the checkout day is free, and a checked-out booking no longer blocks")]
    public async Task allows_a_booking_that_arrives_on_another_booking_s_checkout_day()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                GuestHistory.Registered(email: "guest@example.com"),
                BookingHistory.Booked(roomNumber: 101, checkIn: new DateOnly(2026, 8, 10), checkOut: new DateOnly(2026, 8, 14)));
        // Howard's example states no Authorize Hold reply, but a booking is accepted only once the card is secured
        GivenTheHoldIsApproved("auth-001");
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 14))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 16)), "/api/bookings");

        ThenEvents(Specify<RoomBooked>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 14))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 16)));
        ThenMessageSent<RoomBookedV1>();
    }

    [BobcatSpec(Name = "Allows a booking of another room for overlapping dates", Rule = "A room holds one booking a night; the checkout day is free, and a checked-out booking no longer blocks")]
    public async Task allows_a_booking_of_another_room_for_overlapping_dates()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101),
                RoomHistory.Added(roomNumber: 102),
                GuestHistory.Registered(email: "guest@example.com"),
                BookingHistory.Booked(roomNumber: 101, checkIn: new DateOnly(2026, 8, 10), checkOut: new DateOnly(2026, 8, 14)));
        // Howard's example states no Authorize Hold reply, but a booking is accepted only once the card is secured
        GivenTheHoldIsApproved("auth-001");
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(102))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 12))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 16)), "/api/bookings");

        ThenEvents(Specify<RoomBooked>()
                    .With(x => x.RoomNumber, new RoomNumber(102))
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 12))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 16)));
        ThenMessageSent<RoomBookedV1>();
    }

    [BobcatSpec(Name = "Refuses a booking when the card is declined", Rule = "A booking is accepted only once the card holds 75% of the stay's cost, rounded to the cent")]
    public async Task refuses_a_booking_when_the_card_is_declined()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, nightlyRate: 180.00m),
                GuestHistory.Registered(email: "guest@example.com"));
        GivenTheHoldIsDeclined();
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 12))
                    .With(x => x.CardToken, "tok-visa-4242"), "/api/bookings");

        await ThenRefused("card-declined", "The card was declined");
    }

    [BobcatSpec(Name = "Rounds the hold to the cent", Rule = "A booking is accepted only once the card holds 75% of the stay's cost, rounded to the cent")]
    public async Task rounds_the_hold_to_the_cent()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, nightlyRate: 99.99m),
                GuestHistory.Registered(email: "guest@example.com"));
        GivenTheHoldIsApproved("auth-003");
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 11))
                    .With(x => x.CardToken, "tok-visa-4242"), "/api/bookings");

        ThenEvents(Specify<RoomBooked>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.TotalCost, 99.99m)
                    .With(x => x.HoldAmount, 74.99m)
                    .With(x => x.AuthorizationId, "auth-003"));
        ThenMessageSent<RoomBookedV1>();
    }

    [BobcatSpec(Name = "Refuses a stay that starts in the past", Rule = "A stay is at least one night, starts today or later and ends within 180 days")]
    public async Task refuses_a_stay_that_starts_in_the_past()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, nightlyRate: 180.00m),
                GuestHistory.Registered(email: "guest@example.com"));
        GivenTheDateIs(new DateOnly(2026, 8, 11));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 12))
                    .With(x => x.CardToken, "tok-visa-4242"), "/api/bookings");

        await ThenRefused("stay-in-past", "Past nights can't be booked");
        ThenThePaymentGatewayIsNeverAsked();
    }

    [BobcatSpec(Name = "Books a stay that starts today", Rule = "A stay is at least one night, starts today or later and ends within 180 days")]
    public async Task books_a_stay_that_starts_today()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, nightlyRate: 180.00m),
                GuestHistory.Registered(email: "guest@example.com"));
        GivenTheDateIs(new DateOnly(2026, 8, 10));
        GivenTheHoldIsApproved("auth-004");

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 12))
                    .With(x => x.CardToken, "tok-visa-4242"), "/api/bookings");

        ThenEvents(Specify<RoomBooked>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2026, 8, 10))
                    .With(x => x.CheckOut, new DateOnly(2026, 8, 12))
                    .With(x => x.AuthorizationId, "auth-004"));
        ThenMessageSent<RoomBookedV1>();
    }

    [BobcatSpec(Name = "Refuses a stay that ends more than 180 days out", Rule = "A stay is at least one night, starts today or later and ends within 180 days")]
    public async Task refuses_a_stay_that_ends_more_than_180_days_out()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, nightlyRate: 180.00m),
                GuestHistory.Registered(email: "guest@example.com"));
        GivenTheDateIs(new DateOnly(2026, 8, 1));

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2027, 1, 27))
                    .With(x => x.CheckOut, new DateOnly(2027, 1, 29))
                    .With(x => x.CardToken, "tok-visa-4242"), "/api/bookings");

        await ThenRefused("booking-window-exceeded", "Bookings can be made up to 180 days ahead");
        ThenThePaymentGatewayIsNeverAsked();
    }

    [BobcatSpec(Name = "Books a stay that ends exactly 180 days out", Rule = "A stay is at least one night, starts today or later and ends within 180 days")]
    public async Task books_a_stay_that_ends_exactly_180_days_out()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, nightlyRate: 180.00m),
                GuestHistory.Registered(email: "guest@example.com"));
        GivenTheDateIs(new DateOnly(2026, 8, 1));
        GivenTheHoldIsApproved("auth-004");

        await WhenPosted(Specify<BookRoom>()
                    .With(x => x.Email, new GuestEmail("guest@example.com"))
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2027, 1, 26))
                    .With(x => x.CheckOut, new DateOnly(2027, 1, 28))
                    .With(x => x.CardToken, "tok-visa-4242"), "/api/bookings");

        ThenEvents(Specify<RoomBooked>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CheckIn, new DateOnly(2027, 1, 26))
                    .With(x => x.CheckOut, new DateOnly(2027, 1, 28))
                    .With(x => x.AuthorizationId, "auth-004"));
        ThenMessageSent<RoomBookedV1>();
    }
}
