using HotelManagement.Specs.Support;

namespace HotelManagement.Specs.Availability;

// The per-room document behind the Booking Screen's search (Jeremy, round 2)
[BobcatFeature("RoomAvailability")]
[BobcatSlice(SliceType = typeof(RoomAvailability))]
public class room_availability_specs(AppFixture app) : HotelManagementHttpSpec(app)
{
    [BobcatSpec(Name = "A room's calendar is its seeded nights, less the nights its bookings occupy")]
    public async Task a_room_s_calendar_is_its_seeded_nights_less_the_nights_its_bookings_occupy()
    {
        await GivenHistory(
            RoomHistory.Rolled(roomNumber: 101, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)),
            BookingHistory.Booked(roomNumber: 101, checkIn: new DateOnly(2026, 9, 10), checkOut: new DateOnly(2026, 9, 14)),
            BookingHistory.CheckedOut(roomNumber: 101, checkOut: new DateOnly(2026, 9, 14), checkedOutAt: new DateTimeOffset(2026, 9, 11, 8, 0, 0, TimeSpan.Zero)));

        await ThenReadModel<RoomAvailability>(new RoomNumber(101), Specify<RoomAvailability>()
            .With(x => x.FirstNight, new DateOnly(2026, 8, 25))
            .With(x => x.LastNight, new DateOnly(2027, 2, 21))
            .With(x => x.Occupied, Expect.Exactly(new NightRange(new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 11)))));
    }

    [BobcatSpec(Name = "A later roll moves the start of the calendar")]
    public async Task a_later_roll_moves_the_start_of_the_calendar()
    {
        await GivenHistory(
            RoomHistory.Rolled(roomNumber: 101, fromNight: new DateOnly(2026, 8, 25), throughNight: new DateOnly(2027, 2, 21)),
            BookingHistory.Booked(roomNumber: 101, checkIn: new DateOnly(2026, 8, 26), checkOut: new DateOnly(2026, 8, 28)),
            RoomHistory.Rolled(roomNumber: 101, fromNight: new DateOnly(2026, 9, 1), throughNight: new DateOnly(2027, 2, 28)));

        await ThenReadModel<RoomAvailability>(new RoomNumber(101), Specify<RoomAvailability>()
            .With(x => x.FirstNight, new DateOnly(2026, 9, 1))
            .With(x => x.LastNight, new DateOnly(2027, 2, 28))
            .With(x => x.Occupied, Expect.NoItems()));
    }
}
