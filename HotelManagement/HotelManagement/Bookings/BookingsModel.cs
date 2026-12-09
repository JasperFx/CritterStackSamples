using JasperFx.Events.EventModeling;
using HotelManagement.Guests;

namespace HotelManagement.Bookings;

public class BookingsModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("Bookings");

        model.Command<BookRoom>()
            .TriggeredBy("A guest books a room", TriggerKind.Http)
            .Actor("Guest")
            .FromScreen("Booking Screen")
            .Describe("Books a room for [checkIn, checkOut) and holds 75% of the stay's cost on the card.")
            .Decides<BookingDecision>()
                .ByTag<RoomNumber>(nameof(BookRoom.RoomNumber))
                .ByTag<GuestEmail>(nameof(BookRoom.Email))
            .Emits<RoomBooked>().TaggedBy<BookingId>().TaggedBy<RoomNumber>()
            .ExternalSystem("Payment Gateway", ExternalSystemDirection.Outbound)
            .Refuses("No room with that number exists")
            .Refuses("No guest is registered with that email")
            .Refuses("Check-out must be after check-in")
            .Refuses("Past nights can't be booked")
            .Refuses("Bookings can be made up to 180 days ahead")
            .Refuses("Room is not available for the requested dates")
            .Refuses("The card was declined");

        model.View<BookingLookup>()
            .From<RoomBooked>()
            .Describe("Which room each booking is for.");

        model.Query<BookingLookup>("GET /api/bookings/{bookingId}/room")
            .TriggeredBy("The Check-in Screen looks up the room", TriggerKind.Http)
            .Actor("Guest")
            .FromScreen("Check-in Screen");
    }
}
