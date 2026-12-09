using JasperFx.Events.EventModeling;
using HotelManagement.Bookings;
using HotelManagement.Guests;
using HotelManagement.Rooms;

namespace HotelManagement.Stays;

public class StaysModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("Stays");

        model.Command<CheckIn>()
            .TriggeredBy("A guest checks in", TriggerKind.Http)
            .Actor("Guest")
            .FromScreen("Check-in Screen")
            .Decides<CheckInDecision>()
                .ByTag<BookingId>(nameof(CheckIn.BookingId))
                .ByTag<GuestEmail>(nameof(CheckIn.Email))
                .ByTag<RoomNumber>(nameof(CheckIn.RoomNumber))
            .Emits<CheckedIn>().TaggedBy<BookingId>().TaggedBy<GuestEmail>()
            .Refuses("No booking matches that id and email")
            .Refuses("This booking has already been checked in")
            .Refuses("Check-in opens on the first day of the stay")
            .Refuses("This stay has already ended")
            .Refuses("This room is still being cleaned");

        model.Command<CheckOut>()
            .TriggeredBy("A guest checks out", TriggerKind.Http)
            .Actor("Guest")
            .FromScreen("Check-out Screen")
            .Decides<CheckOutDecision>().ByTag<BookingId>(nameof(CheckOut.BookingId))
            .Emits<CheckedOut>().TaggedBy<BookingId>().TaggedBy<RoomNumber>().TaggedBy<GuestEmail>()
            .Refuses("No booking matches that id and email")
            .Refuses("This booking has not been checked in")
            .Refuses("This booking has already been checked out");

        model.Translation("Hotel Proximity Translator")
            .On<PositionUpdated>().External("Guest's phone")
            .Decides<PresenceDecision>().ByTag<GuestEmail>()
            .Emits<GuestLeftHotel>().TaggedBy<GuestEmail>()
            .Emits<GuestArrivedAtHotel>().TaggedBy<GuestEmail>()
            .Describe("Records each change in whether a checked-in guest is at the hotel, and only changes.");

        model.View<GuestRoster>()
            .From<CheckedIn>()
            .From<GuestLeftHotel>()
            .From<GuestArrivedAtHotel>()
            .From<CheckedOut>()
            .Describe("One row per checked-in booking, and whether the guest is at the hotel.");

        model.Automation("Check-out Automation")
            .On<CheckedIn>()
            .On<GuestLeftHotel>()
            .Reads<GuestRoster>()
            .Publishes<CheckOutDepartedGuest>()
            .Describe("A roster row is due when the guest is away an hour past checkOutBy.");

        model.Command<CheckOutDepartedGuest>()
            .TriggeredBy("The Check-out Automation", TriggerKind.MessageHandler)
            .Decides<DepartedGuestDecision>()
                .ByTag<BookingId>(nameof(CheckOutDepartedGuest.BookingId))
                .ByTag<GuestEmail>(nameof(CheckOutDepartedGuest.Email))
            .Emits<CheckedOut>().TaggedBy<BookingId>().TaggedBy<RoomNumber>().TaggedBy<GuestEmail>()
            .Refuses("This booking has not been checked in");
    }
}
