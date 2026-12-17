using HotelManagement.Contracts;
using HotelManagement.Examples;
using JasperFx.Events.EventModeling;

namespace HotelManagement.Bookings;

public class BookingsModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Hotel").InChapter("Bookings");

        // Two branches: the room's history by room number and the guest's registration by email.
        // Jeremy, round 2: the card hold is a Before step after the other refusals; OnCommitFailed voids it
        model.Command<BookRoom>()
            .Actor("Guest").FromScreen("Booking Screen")
            .TriggeredBy("A guest books a room", TriggerKind.Human)
            .Decides<BookRoomDecision>().ByTag<RoomNumber>(nameof(BookRoom.RoomNumber)).ByTag<GuestEmail>(nameof(BookRoom.Email))
            .Emits<RoomBooked>().TaggedBy<BookingId>().TaggedBy<RoomNumber>()
            .Publishes<RoomBookedV1>().ExternalSystem("Partner systems", ExternalSystemDirection.Outbound)
            .Publishes<VoidCardHold>().ExternalSystem("Payment gateway", ExternalSystemDirection.Outbound)
            .Rule("Only a room that was added can be booked, by a registered guest")
            .Rule("A stay is at least one night, starts today or later and ends within 180 days")
            .Rule("A room holds one booking a night; the checkout day is free, and a checked-out booking no longer blocks")
            .Rule("A booking is accepted only once the card holds 75% of the stay's cost, rounded to the cent")
            .Refuses("No room with that number exists")
            .Refuses("No guest is registered with that email")
            .Refuses("Check-out must be after check-in")
            .Refuses("Past nights can't be booked")
            .Refuses("Bookings can be made up to 180 days ahead")
            .Refuses("Room is not available for the requested dates")
            .Refuses("The card was declined")
            .WithBookRoomExamples();

        model.Shape<RoomBooked>()
            .Field("BookingId").Generated()
            .Field("BookedAt").Generated()
            .Field("NightlyRate").AccumulatedFrom<BookRoomDecision>()
            .Field("TotalCost").AccumulatedFrom<BookRoomDecision>()
            .Field("HoldAmount").AccumulatedFrom<BookRoomDecision>()
            .Field("AuthorizationId").Generated().Describe("The payment gateway's reply to Authorize Hold");

        // Releases the card hold of a booking whose save lost the race for the room (Jeremy, round 6)
        model.Command<VoidCardHold>()
            .TriggeredBy("Book Room lost the race after placing the hold", TriggerKind.MessageHandler)
            .NoAggregate()
            .ExternalSystem("Payment gateway", ExternalSystemDirection.Outbound);

        model.View<BookingLookup>()
            .From<RoomBooked>()
            .WithBookingLookupExamples();

        model.Query<BookingLookup>("GET /api/bookings/{bookingId}/room")
            .Actor("Guest").FromScreen("Check-in Screen")
            .TriggeredBy("The check-in screen finds the booking's room", TriggerKind.Human);

        model.Message<RoomBookedV1>().Delivery(DeliveryGuarantee.AtLeastOnce).OrderedBy(x => x.BookingId);
        model.Message<VoidCardHold>().Delivery(DeliveryGuarantee.AtLeastOnce);
    }
}
