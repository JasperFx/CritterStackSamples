using JasperFx.Events.EventModeling;
using HotelManagement.Bookings;
using HotelManagement.Rooms;
using HotelManagement.Stays;

namespace HotelManagement.Availability;

public class AvailabilityModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("Availability");

        model.Translation("Week Elapsed")
            .On<WeekElapsed>().External("Weekly clock")
            .Publishes<ExtendBookingWindow>()
            .Describe("Every tick names the Monday of its ISO week.");

        model.Command<ExtendBookingWindow>()
            .TriggeredBy("A week has gone by", TriggerKind.MessageHandler)
            .Decides<BookingWindowDecision>().ByTag<BookingWeek>()
            .Emits<BookingWindowExtended>().TaggedBy<BookingWeek>()
            .Describe("Extends the window to 180 days past the week's Monday. A week already extended is ignored.");

        model.View<BookingWindow>()
            .From<BookingWindowExtended>()
            .Describe("The latest week extended. Never moves backwards.");

        model.View<AvailabilityHorizon>()
            .From<RoomAdded>()
            .From<AvailabilityRolled>()
            .Describe("How far each room's availability is seeded.");

        model.Automation("Availability Maintainer")
            .On<RoomAdded>()
            .On<BookingWindowExtended>()
            .On<AvailabilityRolled>()
            .Reads<BookingWindow>()
            .Reads<AvailabilityHorizon>()
            .Publishes<RollAvailability>()
            .Describe("Rolls every room that is behind the booking window: never seeded, or seeded short of requiredThrough.");

        model.Command<RollAvailability>()
            .TriggeredBy("The Availability Maintainer", TriggerKind.MessageHandler)
            .Decides<RollAvailabilityDecision>().ByTag<RoomNumber>(nameof(RollAvailability.RoomNumber))
            .Emits<AvailabilityRolled>().TaggedBy<RoomNumber>()
            .Refuses("No room with that number exists");

        model.View<RoomAvailability>()
            .From<AvailabilityRolled>()
            .From<RoomBooked>()
            .From<CheckedOut>()
            .Describe("One row per room per night. The night is the one key no event carries: each event names a range of nights.");

        model.Query<RoomAvailability>("GET /api/availability")
            .TriggeredBy("A guest searches for a room", TriggerKind.Http)
            .Actor("Guest")
            .FromScreen("Booking Screen")
            .Refuses("Check-out must be after check-in")
            .Refuses("Choose a room type, or Any");
    }
}
