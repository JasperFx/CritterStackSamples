namespace HotelManagement.Infrastructure;

// Jeremy, round 4: the hotel's time zone is configuration (default UTC), with the checkout time,
// the booking window and the grounds (Howard's rectangle, edges included)
public class HotelSettings
{
    public string TimeZone { get; set; } = "UTC";
    public TimeOnly CheckOutTime { get; set; } = new(10, 0);
    public int BookingWindowDays { get; set; } = 180;
    public HotelGrounds Grounds { get; set; } = new();

    public TimeZoneInfo Zone => TimeZoneInfo.FindSystemTimeZoneById(TimeZone);
}

public class HotelGrounds
{
    public double MinLatitude { get; set; } = 47.6200;
    public double MaxLatitude { get; set; } = 47.6210;
    public double MinLongitude { get; set; } = -122.3500;
    public double MaxLongitude { get; set; } = -122.3480;

    public bool Contains(double latitude, double longitude)
        => latitude >= MinLatitude && latitude <= MaxLatitude
           && longitude >= MinLongitude && longitude <= MaxLongitude;
}
