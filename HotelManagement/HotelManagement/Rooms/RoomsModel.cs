using HotelManagement.Bookings;
using HotelManagement.Examples;
using HotelManagement.Stays;
using JasperFx.Events.EventModeling;

namespace HotelManagement.Rooms;

public class RoomsModel : EventModelDefinition
{
    public override void Configure(EventModelBuilder model)
    {
        model.InDomain("Hotel").InChapter("Rooms");

        model.Command<AddRoom>()
            .Actor("Manager").FromScreen("Room Management")
            .TriggeredBy("The manager adds a room", TriggerKind.Human)
            .Decides<AddRoomDecision>().ByTag<RoomNumber>(nameof(AddRoom.RoomNumber))
            .Emits<RoomAdded>().TaggedBy<RoomNumber>()
            .Rule("At most one room per room number")
            .Rule("Any is reserved and cannot be a room type, compared without regard to case")
            .Refuses("A room with that number already exists")
            .Refuses("Any is reserved and cannot be a room type")
            .WithAddRoomExamples();

        model.View<RoomInventory>()
            .From<RoomAdded>();

        model.Query<RoomInventory>("GET /api/rooms")
            .Actor("Manager").FromScreen("Room Management")
            .TriggeredBy("The manager looks at the inventory", TriggerKind.Human)
            .WithRoomInventoryExamples();

        model.Command<ReadyRoom>()
            .Actor("Manager").FromScreen("Maintenance UI")
            .TriggeredBy("The manager marks a room clean", TriggerKind.Human)
            .Decides<ReadyRoomDecision>().ByTag<RoomNumber>(nameof(ReadyRoom.RoomNumber))
            .Emits<RoomReadied>().TaggedBy<RoomNumber>()
            .Rule("Only a room that was added can be readied")
            .Rule("A room is readied only after a checkout it has not been readied since")
            .Refuses("No room with that number exists")
            .Refuses("This room has nothing to clean")
            .WithReadyRoomExamples();

        model.Shape<RoomReadied>().Field("ReadiedAt").Generated();

        model.View<CleaningSchedule>()
            .From<RoomBooked>()
            .From<CheckedOut>()
            .From<RoomReadied>()
            .Rule("One cleaning job per booking")
            .Rule("Room Readied cleans only the room's jobs that need cleaning")
            .WithCleaningScheduleExamples();

        model.Shape<CleaningSchedule>()
            .Field("GuestCheckOut").From<RoomBooked>(x => x.CheckOut)
            .Field("CleaningStatus").AccumulatedFrom<RoomBooked>().AccumulatedFrom<CheckedOut>().AccumulatedFrom<RoomReadied>();

        model.Query<CleaningSchedule>("GET /api/cleaning-schedule")
            .Actor("Manager").FromScreen("Maintenance UI")
            .TriggeredBy("The manager looks at the cleaning schedule", TriggerKind.Human);
    }
}
