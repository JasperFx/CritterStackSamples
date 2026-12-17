namespace HotelManagement.Availability;

// Jeremy, round 2: one document per room. Its seeded calendar is [FirstNight, LastNight], both inclusive, and the
// nights its bookings occupy are ranges [From, Until), Until being the checkout day, which is free
public class RoomAvailability
{
    public RoomNumber Id { get; set; }
    public string RoomType { get; set; } = "";
    public int Capacity { get; set; }
    public decimal NightlyRate { get; set; }
    public DateOnly? FirstNight { get; set; }
    public DateOnly? LastNight { get; set; }
    public List<NightRange> Occupied { get; set; } = [];

    public bool IsAvailable(DateOnly night)
        => FirstNight <= night && night <= LastNight && !Occupied.Any(x => x.From <= night && night < x.Until);
}

public record NightRange(DateOnly From, DateOnly Until);
