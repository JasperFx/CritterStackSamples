namespace HotelManagement.Infrastructure;

/// <summary>
/// The hotel's fixed configuration, in one place. The Event Model calls each of these "fixed configuration for
/// now": a later model could turn any of them into events.
/// </summary>
public static class HotelPolicy
{
    /// <summary>
    /// The hotel's time zone. "Today" and "the day of checkout" are dates here. The model's examples take it to be
    /// UTC, and so does the sample.
    /// </summary>
    public static readonly TimeZoneInfo TimeZone = TimeZoneInfo.Utc;

    /// <summary>Checkout time on the last day of a stay.</summary>
    public static readonly TimeOnly CheckoutTime = new(10, 0);

    /// <summary>How long after checkout time the Check-out Automation checks out a guest who has left.</summary>
    public static readonly TimeSpan DepartedGuestGrace = TimeSpan.FromHours(1);

    /// <summary>Bookings are taken, and availability seeded, this far ahead.</summary>
    public const int BookingHorizonDays = 180;

    /// <summary>The share of a stay's cost held on the card when it is booked.</summary>
    public const decimal HoldShare = 0.75m;

    // The hotel's grounds, edges included
    public const double MinLatitude = 47.6200;
    public const double MaxLatitude = 47.6210;
    public const double MinLongitude = -122.3500;
    public const double MaxLongitude = -122.3480;

    public static bool IsOnTheGrounds(double latitude, double longitude)
        => latitude is >= MinLatitude and <= MaxLatitude && longitude is >= MinLongitude and <= MaxLongitude;

    /// <summary>The date of an instant in the hotel's time zone.</summary>
    public static DateOnly DateOf(DateTimeOffset instant)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, TimeZone).DateTime);

    /// <summary>Today, in the hotel's time zone, by the clock the decision is given.</summary>
    public static DateOnly Today(this TimeProvider time) => DateOf(time.GetUtcNow());

    /// <summary>An hour of a day in the hotel's time zone, as an instant.</summary>
    public static DateTimeOffset At(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time);
        return new DateTimeOffset(local, TimeZone.GetUtcOffset(local));
    }

    /// <summary>When a guest is expected to have checked out: checkout time on the booking's checkout date.</summary>
    public static DateTimeOffset CheckOutBy(DateOnly checkOut) => At(checkOut, CheckoutTime);

    /// <summary>The number of nights in a half-open stay [checkIn, checkOut).</summary>
    public static int NightsBetween(DateOnly checkIn, DateOnly checkOut) => checkOut.DayNumber - checkIn.DayNumber;

    /// <summary>Every night of a half-open stay [checkIn, checkOut).</summary>
    public static IEnumerable<DateOnly> Nights(DateOnly checkIn, DateOnly checkOut)
    {
        for (var night = checkIn; night < checkOut; night = night.AddDays(1)) yield return night;
    }

    /// <summary>The Monday of the ISO week containing <paramref name="date"/>.</summary>
    public static DateOnly MondayOf(DateOnly date)
        => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
