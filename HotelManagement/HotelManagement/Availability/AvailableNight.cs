namespace HotelManagement.Availability;

// One row of the Booking Screen's answer: a room on a night of the stay asked for (Howard's Room Availability row)
public record AvailableNight(RoomNumber RoomNumber, DateOnly Night, string RoomType, int Capacity, decimal NightlyRate, bool IsAvailable);
