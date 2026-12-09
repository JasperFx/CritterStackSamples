namespace HotelManagement.Availability;

/// <summary>The current booking window: one value, never a row per week.</summary>
public class BookingWindow
{
    public const string TheWindow = "current";

    public string Id { get; set; } = TheWindow;
    public DateOnly WeekOf { get; set; }
    public DateOnly RequiredThrough { get; set; }

    public void Apply(BookingWindowExtended e)
    {
        // TODO: fold BookingWindowExtended into the view
    }
}
