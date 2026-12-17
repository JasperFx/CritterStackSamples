using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Rooms;

// Howard Dierking's examples for 'view-cleaning-schedule' (domain-source/slices/view-cleaning-schedule.md), one specification each
[BobcatFeature("CleaningSchedule")]
[BobcatSlice(SliceType = typeof(CleaningSchedule))]
public class cleaning_schedule_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "Schedules a job when a room is booked")]
    public async Task schedules_a_job_when_a_room_is_booked()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)));


        await ThenReadModel<CleaningSchedule>(Ids.Booking("bk-001").Value, Specify<CleaningSchedule>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12))
                    .With(x => x.CleaningStatus, "Scheduled"));
    }

    [BobcatSpec(Name = "Needs cleaning once the guest checks out")]
    public async Task needs_cleaning_once_the_guest_checks_out()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                BookingHistory.CheckedOut(bookingId: "bk-001", roomNumber: 101));


        await ThenReadModel<CleaningSchedule>(Ids.Booking("bk-001").Value, Specify<CleaningSchedule>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12))
                    .With(x => x.CleaningStatus, "Needs cleaning"));
    }

    [BobcatSpec(Name = "Clean once the room is readied")]
    public async Task clean_once_the_room_is_readied()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                BookingHistory.CheckedOut(bookingId: "bk-001", roomNumber: 101),
                RoomHistory.Readied(roomNumber: 101));


        await ThenReadModel<CleaningSchedule>(Ids.Booking("bk-001").Value, Specify<CleaningSchedule>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12))
                    .With(x => x.CleaningStatus, "Clean"));
    }

    [BobcatSpec(Name = "Readying doesn't clean a job whose guest hasn't left", Rule = "Room Readied cleans only the room's jobs that need cleaning")]
    public async Task readying_doesn_t_clean_a_job_whose_guest_hasn_t_left()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101),
                RoomHistory.Readied(roomNumber: 101));


        await ThenReadModel<CleaningSchedule>(Ids.Booking("bk-001").Value, Specify<CleaningSchedule>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.CleaningStatus, "Scheduled"));
    }

    [BobcatSpec(Name = "Two bookings of a room are two jobs", Rule = "One cleaning job per booking")]
    public async Task two_bookings_of_a_room_are_two_jobs()
    {
        await GivenHistory(BookingHistory.Booked(bookingId: "bk-001", roomNumber: 101, checkOut: new DateOnly(2026, 9, 12)),
                BookingHistory.Booked(bookingId: "bk-002", roomNumber: 101, checkOut: new DateOnly(2026, 9, 15)));


        await ThenReadModel<CleaningSchedule>(Ids.Booking("bk-001").Value, Specify<CleaningSchedule>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 12))
                    .With(x => x.CleaningStatus, "Scheduled"));
        await ThenReadModel<CleaningSchedule>(Ids.Booking("bk-002").Value, Specify<CleaningSchedule>()
                    .With(x => x.RoomNumber, new RoomNumber(101))
                    .With(x => x.GuestCheckOut, new DateOnly(2026, 9, 15))
                    .With(x => x.CleaningStatus, "Scheduled"));
    }
}
