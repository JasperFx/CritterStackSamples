using Microsoft.Extensions.Options;

namespace HotelManagement.Infrastructure;

// "Today" and the checkout deadline in the hotel's time zone, from the TimeProvider the decision is given
public class HotelClock(TimeProvider time, IOptions<HotelSettings> settings)
{
    public HotelSettings Settings => settings.Value;

    public DateTimeOffset Now => time.GetUtcNow();

    public DateOnly Today => DayOf(Now);

    public DateOnly DayOf(DateTimeOffset instant)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Settings.Zone).DateTime);

    // 10:00 hotel time on the checkout date
    public DateTimeOffset CheckOutBy(DateOnly checkOut) => At(checkOut, Settings.CheckOutTime);

    public DateTimeOffset At(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time);
        var offset = Settings.Zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}
