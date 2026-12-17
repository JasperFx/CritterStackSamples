using HotelManagement.Contracts;
using HotelManagement.Examples;
using JasperFx.Events.EventModeling;

namespace HotelManagement.Stays;

public class StaysModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Hotel").InChapter("Stays");

        // Three branches: the booking, the guest's registration, the room's cleaning
        model.Command<CheckIn>()
            .Actor("Guest").FromScreen("Check-in Screen")
            .TriggeredBy("A guest checks in", TriggerKind.Human)
            .Decides<CheckInDecision>()
                .ByTag<BookingId>(nameof(CheckIn.BookingId))
                .ByTag<GuestEmail>(nameof(CheckIn.Email))
                .ByTag<RoomNumber>(nameof(CheckIn.RoomNumber))
            .Emits<CheckedIn>().TaggedBy<BookingId>().TaggedBy<GuestEmail>()
            .Publishes<GuestCheckedInV1>().ExternalSystem("Partner systems", ExternalSystemDirection.Outbound)
            .Rule("Only the booking's own email and room can check it in")
            .Rule("A booking is checked in once")
            .Rule("A guest checks in on a night of the stay")
            .Rule("A room checked out since it was last readied is not ready")
            .Refuses("No booking matches that id and email")
            .Refuses("This booking has already been checked in")
            .Refuses("Check-in opens on the first day of the stay")
            .Refuses("This stay has already ended")
            .Refuses("This room is still being cleaned")
            .WithCheckInExamples();

        model.Shape<CheckedIn>()
            .Field("GuestName").AccumulatedFrom<CheckInDecision>()
            .Field("CheckOut").AccumulatedFrom<CheckInDecision>()
            .Field("CheckedInAt").Generated();

        model.Command<CheckOut>()
            .Actor("Guest").FromScreen("Check-out Screen")
            .TriggeredBy("A guest checks out", TriggerKind.Human)
            .Decides<CheckOutDecision>().ByTag<BookingId>(nameof(CheckOut.BookingId))
            .Emits<CheckedOut>().TaggedBy<BookingId>().TaggedBy<RoomNumber>().TaggedBy<GuestEmail>()
            .Publishes<GuestCheckedOutV1>().ExternalSystem("Partner systems", ExternalSystemDirection.Outbound)
            .Rule("Only the booking's own email can check it out")
            .Rule("Only a checked-in booking is checked out, once")
            .Rule("A guest may check out at any time during the stay")
            .Refuses("No booking matches that id and email")
            .Refuses("This booking has not been checked in")
            .Refuses("This booking has already been checked out")
            .WithCheckOutExamples();

        model.Shape<CheckedOut>()
            .Field("RoomNumber").AccumulatedFrom<CheckOutDecision>().AccumulatedFrom<CheckOutDepartedGuestDecision>()
            .Field("CheckOut").AccumulatedFrom<CheckOutDecision>().AccumulatedFrom<CheckOutDepartedGuestDecision>()
            .Field("CheckedOutAt").Generated();

        model.Translation("HotelProximityTranslator")
            .Command<PositionUpdated>()
            .TriggeredBy("A guest's phone reports its position", TriggerKind.External)
            .ExternalSystem("Guest phones", ExternalSystemDirection.Inbound)
            .Decides<GuestWhereabouts>().ByTag<GuestEmail>(nameof(PositionUpdated.Email))
            .Emits<GuestLeftHotel>().TaggedBy<GuestEmail>()
            .Emits<GuestArrivedAtHotel>().TaggedBy<GuestEmail>()
            .Rule("Only a change in where a checked-in guest is gets recorded")
            .Rule("Checking in starts the guest at the hotel")
            .WithHotelProximityTranslatorExamples();

        model.Shape<GuestLeftHotel>().Field("DepartedAt").From<PositionUpdated>(x => x.Timestamp);
        model.Shape<GuestArrivedAtHotel>().Field("ArrivedAt").From<PositionUpdated>(x => x.Timestamp);

        model.View<GuestRoster>()
            .From<CheckedIn>()
            .From<GuestLeftHotel>()
            .From<GuestArrivedAtHotel>()
            .From<CheckedOut>()
            .Rule("Leaving and arriving apply to every row of the guest")
            .Rule("A checked-out booking leaves the roster")
            .WithGuestRosterExamples();

        model.Shape<GuestRoster>()
            .Field("CheckOutBy").AccumulatedFrom<CheckedIn>()
            .Field("IsPresent").AccumulatedFrom<CheckedIn>().AccumulatedFrom<GuestLeftHotel>().AccumulatedFrom<GuestArrivedAtHotel>();

        // Jeremy, round 3: a timer per stay. Check-in schedules the look for checkOutBy + 1 hour, and a guest
        // leaving looks again; the command decides from the events, not from the roster
        model.Automation("CheckOutAutomation")
            .On<CheckedIn>()
            .On<GuestLeftHotel>()
            .Reads<GuestRoster>()
            .Command<CheckOutDepartedGuest>()
            .Decides<CheckOutDepartedGuestDecision>()
                .ByTag<BookingId>(nameof(CheckOutDepartedGuest.BookingId))
                .ByTag<GuestEmail>(nameof(CheckOutDepartedGuest.Email))
            .Emits<CheckedOut>().TaggedBy<BookingId>().TaggedBy<RoomNumber>().TaggedBy<GuestEmail>()
            .Publishes<GuestCheckedOutV1>().ExternalSystem("Partner systems", ExternalSystemDirection.Outbound)
            .Rule("A guest away an hour after checkout time is checked out")
            .Rule("A booking is checked out once")
            .Rule("Only a checked-in booking is checked out")
            .Refuses("This booking has not been checked in")
            .WithCheckOutDepartedGuestExamples();

        // Jeremy, round 5: a lost position is harmless, a duplicate changes nothing, but one guest's reports in order
        model.Message<PositionUpdated>().Delivery(DeliveryGuarantee.FireAndForget).OrderedBy(x => x.Email);

        // Jeremy, round 6
        model.Message<CheckedIn>().Delivery(DeliveryGuarantee.AtLeastOnce);
        model.Message<GuestLeftHotel>().Delivery(DeliveryGuarantee.AtLeastOnce);
        model.Message<CheckOutDepartedGuest>().Delivery(DeliveryGuarantee.AtLeastOnce);

        // Jeremy, round 7
        model.Message<GuestCheckedInV1>().Delivery(DeliveryGuarantee.AtLeastOnce).OrderedBy(x => x.BookingId);
        model.Message<GuestCheckedOutV1>().Delivery(DeliveryGuarantee.AtLeastOnce).OrderedBy(x => x.BookingId);
    }
}
