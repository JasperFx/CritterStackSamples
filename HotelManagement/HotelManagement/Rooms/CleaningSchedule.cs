using JasperFx;

namespace HotelManagement.Rooms;

/// <summary>One cleaning job on the housekeeping list: a booking's room, on the guest's checkout date.</summary>
public class CleaningSchedule
{
    public const string Scheduled = "Scheduled";
    public const string NeedsCleaning = "Needs cleaning";
    public const string Clean = "Clean";

    [Identity] public Guid BookingId { get; set; }
    public int RoomNumber { get; set; }
    public DateOnly GuestCheckOut { get; set; }
    public string CleaningStatus { get; set; } = Scheduled;
}
