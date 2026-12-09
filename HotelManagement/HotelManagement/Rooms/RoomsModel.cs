using JasperFx.Events.EventModeling;
using HotelManagement.Bookings;
using HotelManagement.Stays;

namespace HotelManagement.Rooms;

public class RoomsModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InChapter("Rooms");

        model.Command<AddRoom>()
            .TriggeredBy("The Manager adds a room", TriggerKind.Http)
            .Actor("Manager")
            .FromScreen("Room Management")
            .Describe("Adds a room to the inventory. A room number is unique across the hotel, and Any is not a room type.")
            .Decides<AddRoomDecision>().ByTag<RoomNumber>(nameof(AddRoom.RoomNumber))
            .Emits<RoomAdded>().TaggedBy<RoomNumber>()
            .Refuses("A room with that number already exists")
            .Refuses("Any is reserved and cannot be a room type");

        model.View<RoomInventory>()
            .From<RoomAdded>()
            .Describe("Every room in the inventory, in room number order. Bookings do not change it.");

        model.Query<RoomInventoryList>("GET /api/rooms")
            .TriggeredBy("The Manager opens Room Management", TriggerKind.Http)
            .Actor("Manager")
            .FromScreen("Room Management");

        model.View<CleaningSchedule>()
            .From<RoomBooked>()
            .From<CheckedOut>()
            .From<RoomReadied>()
            .Describe("One cleaning job per booking: Scheduled when booked, Needs cleaning once checked out, Clean once readied.");

        model.Query<CleaningJobs>("GET /api/cleaning-schedule")
            .TriggeredBy("The Manager opens the Maintenance UI", TriggerKind.Http)
            .Actor("Manager")
            .FromScreen("Maintenance UI");

        model.Command<ReadyRoom>()
            .TriggeredBy("The Manager marks a room clean", TriggerKind.Http)
            .Actor("Manager")
            .FromScreen("Maintenance UI")
            .Decides<ReadyRoomDecision>().ByTag<RoomNumber>(nameof(ReadyRoom.RoomNumber))
            .Emits<RoomReadied>().TaggedBy<RoomNumber>()
            .Refuses("No room with that number exists")
            .Refuses("This room has nothing to clean");
    }
}
