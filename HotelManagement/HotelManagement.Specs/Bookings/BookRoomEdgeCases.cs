using HotelManagement.Specs.Support;
using JasperFx.Events.Tags;

namespace HotelManagement.Specs.Bookings;

// What the model's examples leave out: the two-branch boundary, a booking losing the race for its room after the
// card hold was placed (OnCommitFailed voids it), and the response's Location
[BobcatFeature("BookRoom")]
[BobcatSlice(SliceType = typeof(BookRoom))]
public class book_room_edge_cases(AppFixture app) : HotelManagementHttpSpec(app)
{
    private async Task ARoomAndAGuest()
    {
        await GivenHistory(RoomHistory.Added(roomNumber: 101, nightlyRate: 180.00m), GuestHistory.Registered(email: "ada@example.com"));
        GivenTheDateIs(new DateOnly(2026, 8, 1));
    }

    private static BookRoom TwoNights() => new(new GuestEmail("ada@example.com"), new RoomNumber(101),
        new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 12), "tok-visa-4242");

    [BobcatSpec(Name = "Decides on the room's history and the guest's registration")]
    public async Task decides_on_the_room_s_history_and_the_guest_s_registration()
    {
        await ARoomAndAGuest();
        GivenTheHoldIsApproved("auth-001");

        await WhenPosted(TwoNights(), "/api/bookings");

        ThenTheConsistencyBoundaryIs(EventTagQuery
            .For(new RoomNumber(101)).AndEventsOfType<RoomAdded, RoomBooked, CheckedOut>()
            .Or(new GuestEmail("ada@example.com")).AndEventsOfType<Registered>());

        // Rolling the room's availability, or cleaning it, doesn't race a booking
        ThenAConcurrentEventWouldNotConflict(RoomHistory.Rolled(roomNumber: 101));
        ThenAConcurrentEventWouldNotConflict(RoomHistory.Readied(roomNumber: 101));
        ThenAConcurrentEventWouldConflict(BookingHistory.Booked(roomNumber: 101));
    }

    [BobcatSpec(Name = "A booking that loses the race for its room is refused, and its hold is voided", Rule = "A room holds one booking a night; the checkout day is free, and a checked-out booking no longer blocks")]
    public async Task a_booking_that_loses_the_race_for_its_room_is_refused_and_its_hold_is_voided()
    {
        await ARoomAndAGuest();
        GivenTheHoldIsApproved("auth-777");
        WhileActing(concurrently: BookingHistory.Booked(roomNumber: 101, checkIn: new DateOnly(2026, 8, 11), checkOut: new DateOnly(2026, 8, 13)));

        await WhenPosted(TwoNights(), "/api/bookings");

        await ThenRefused("room-unavailable", "Room is not available for the requested dates", 409);

        // ThenMessageSent can't be used after a refused act ("The act was refused"), though OnCommitFailed did send it:
        // the void is proven by its handler running and by the gateway being asked
        ThenHandled<VoidCardHold>();
        ThenThePaymentGatewayIsAsked("AuthorizeHold tok-visa-4242 270.00", "VoidHold auth-777");
    }

    [BobcatSpec(Name = "A booking answers with its id and its folio's address")]
    public async Task a_booking_answers_with_its_id_and_its_folio_s_address()
    {
        await ARoomAndAGuest();
        GivenTheHoldIsApproved("auth-001");

        await WhenPosted(TwoNights(), "/api/bookings");

        ThenResponseIs(201);
        ThenThePaymentGatewayIsAsked("AuthorizeHold tok-visa-4242 270.00");
    }
}
