using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Rooms;

[BobcatFeature("GET /api/cleaning-schedule")]
[BobcatSlice(SliceName = "GET /api/cleaning-schedule")]
public class get_api_cleaning_schedule_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    // Howard: jobs are listed by the guest's checkout date, then room number
    [BobcatSpec(Name = "Lists the jobs by checkout date, then room")]
    public async Task lists_the_jobs_by_checkout_date_then_room()
    {
        await GivenHistory(
            BookingHistory.Booked(bookingId: "bk-002", roomNumber: 102, checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 15)),
            BookingHistory.Booked(bookingId: "bk-003", roomNumber: 101, checkIn: new DateOnly(2026, 9, 12), checkOut: new DateOnly(2026, 9, 15)),
            BookingHistory.Booked(bookingId: "bk-001", roomNumber: 103, checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 12)),
            BookingHistory.CheckedOut(bookingId: "bk-001", roomNumber: 103));

        // The view is Async: WhenReading does not wait for the daemon the way ThenReadModel does
        await AfterAsyncDaemonsCatchUpAsync();
        var jobs = await WhenReading<CleaningSchedule[]>("/api/cleaning-schedule");

        ThenMatches(jobs, Expect.Exactly(
            Specify<CleaningSchedule>().With(x => x.RoomNumber, new RoomNumber(103)).With(x => x.CleaningStatus, "Needs cleaning"),
            Specify<CleaningSchedule>().With(x => x.RoomNumber, new RoomNumber(101)).With(x => x.CleaningStatus, "Scheduled"),
            Specify<CleaningSchedule>().With(x => x.RoomNumber, new RoomNumber(102)).With(x => x.CleaningStatus, "Scheduled")));
    }
}
