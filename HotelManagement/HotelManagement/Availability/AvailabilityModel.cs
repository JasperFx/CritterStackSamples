using HotelManagement.Bookings;
using HotelManagement.Examples;
using HotelManagement.Rooms;
using HotelManagement.Stays;
using JasperFx.Events.EventModeling;

namespace HotelManagement.Availability;

public class AvailabilityModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Hotel").InChapter("Availability");

        // The weekly clock's tick names a week by its Monday, worked out from OccurredAt
        model.Translation("ExtendBookingWindow")
            .Command<WeekElapsed>()
            .TriggeredBy("The weekly clock reports a week elapsed", TriggerKind.External)
            .ExternalSystem("Weekly clock", ExternalSystemDirection.Inbound)
            .Decides<BookingWindowDecision>().ByTag<BookingWeek>(nameof(WeekElapsed.OccurredAt))
            .Emits<BookingWindowExtended>().TaggedBy<BookingWeek>()
            .Rule("The window runs from the Monday of the tick's week to 180 days after it")
            .Rule("A week is extended once: a repeated tick changes nothing")
            .WithExtendBookingWindowExamples();

        model.Shape<BookingWindowExtended>()
            .Field("WeekOf").AccumulatedFrom<WeekElapsed>()
            .Field("RequiredThrough").AccumulatedFrom<WeekElapsed>();

        model.View<BookingWindow>()
            .From<BookingWindowExtended>()
            .Rule("The booking window never moves backwards")
            .WithBookingWindowExamples();

        model.Query<BookingWindow>("GET /api/booking-window")
            .TriggeredBy("Anyone checks the booking window", TriggerKind.Http);

        model.View<AvailabilityHorizon>()
            .From<RoomAdded>()
            .From<AvailabilityRolled>()
            .Rule("Seeded through only moves later")
            .WithAvailabilityHorizonExamples();

        model.Shape<AvailabilityHorizon>().Field("SeededThrough").From<AvailabilityRolled>(x => x.ThroughNight);

        // Jeremy, round 3: the Maintainer looks when the window is extended and when a room is added,
        // never after Availability Rolled
        model.Automation("AvailabilityMaintainer")
            .On<BookingWindowExtended>()
            .On<RoomAdded>()
            .Reads<BookingWindow>()
            .Reads<AvailabilityHorizon>()
            .Command<RollAvailability>()
            .Decides<RollAvailabilityDecision>().ByTag<RoomNumber>(nameof(RollAvailability.RoomNumber))
            .Emits<AvailabilityRolled>().TaggedBy<RoomNumber>()
            .Rule("The Maintainer rolls every room behind the window through it")
            .Rule("Nothing is rolled before there is a booking window")
            .Rule("Only a room that was added can be rolled")
            .Rule("A room already seeded through the night is left alone")
            .Rule("A roll seeds a room from the window's Monday through its required night")
            .Refuses("No room with that number exists")
            .WithRollAvailabilityExamples();

        model.Shape<AvailabilityRolled>().Field("RolledAt").Generated();

        model.View<RoomAvailability>()
            .From<AvailabilityRolled>()
            .From<RoomBooked>()
            .From<CheckedOut>();

        model.Shape<RoomAvailability>()
            .Field("FirstNight").AccumulatedFrom<AvailabilityRolled>()
            .Field("LastNight").AccumulatedFrom<AvailabilityRolled>()
            .Field("Occupied").AccumulatedFrom<RoomBooked>().AccumulatedFrom<CheckedOut>();

        model.Query<RoomAvailability>("GET /api/availability")
            .Actor("Guest").FromScreen("Booking Screen")
            .TriggeredBy("A guest searches for a room", TriggerKind.Human)
            .Rule("A stay is at least one night")
            .Rule("A search names a room type, or Any")
            .Rule("A room qualifies when its free nights in the stay equal the nights asked for, counting only nights from today")
            .Rule("A room qualifies when its type matches (Any matches every type) and it seats the party")
            .Rule("A booking occupies its nights up to, not including, its checkout day")
            .Refuses("Check-out must be after check-in")
            .Refuses("Choose a room type, or Any")
            .WithRoomAvailabilityExamples();

        // Jeremy, round 5: the tick must not be lost; a repeat is ignored, and order does not matter
        model.Message<WeekElapsed>().Delivery(DeliveryGuarantee.AtLeastOnce);

        // Jeremy, round 6: the automation's trigger events and its command are AtLeastOnce
        model.Message<BookingWindowExtended>().Delivery(DeliveryGuarantee.AtLeastOnce);
        model.Message<RoomAdded>().Delivery(DeliveryGuarantee.AtLeastOnce);
        model.Message<RollAvailability>().Delivery(DeliveryGuarantee.AtLeastOnce);
    }
}
