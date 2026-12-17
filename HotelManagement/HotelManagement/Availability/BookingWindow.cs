namespace HotelManagement.Availability;

// A single value: the latest week extended
public class BookingWindow
{
    public const string TheWindow = "current";

    public string Id { get; set; } = TheWindow;
    public DateOnly WeekOf { get; set; }
    public DateOnly RequiredThrough { get; set; }
}
