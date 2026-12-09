namespace HotelManagement;

#region sample_hotel_tag_types

// The model's four consistency axes. Every `reads [...] by <axis>` clause in the Event Model names one of them.
// Program.cs registers each as a DCB tag type, and tag rules put them on the events, so the events themselves keep
// plain values (an int room number, a string email) that read naturally in a specification.

/// <summary>A guest, identified by the email they registered with.</summary>
public record GuestEmail(string Value);

/// <summary>A room, identified by its number. There is no surrogate id.</summary>
public record RoomNumber(int Value);

/// <summary>A booking, identified by the id Book Room assigns.</summary>
public record BookingId(Guid Value);

/// <summary>A week of the booking window, by its Monday as yyyy-MM-dd.</summary>
public record BookingWeek(string Value)
{
    public static BookingWeek Of(DateOnly monday) => new(monday.ToString("yyyy-MM-dd"));
}

#endregion
