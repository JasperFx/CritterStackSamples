namespace HotelManagement.Specs.Folios;

/// <summary>The booking the folio examples share: bk-001, Ada, room 101, two nights at 180.00 with 270.00 held.</summary>
public static class FolioHistory
{
    public static RoomBooked Booked(Guid bookingId, DateOnly checkOut, decimal totalCost, decimal holdAmount)
        => new(bookingId, 101, "ada@example.com", new DateOnly(2026, 9, 10), checkOut, "tok-visa-4242",
            180.00m, totalCost, holdAmount, "auth-001", new DateTimeOffset(2026, 8, 1, 12, 0, 0, TimeSpan.Zero));

    public static RoomBooked TwoNights(Guid bookingId) => Booked(bookingId, new DateOnly(2026, 9, 12), 360.00m, 270.00m);

    public static CheckedIn CheckedIn(Guid bookingId)
        => new(bookingId, "ada@example.com", "Ada Lovelace", 101, new DateOnly(2026, 9, 12), new DateTimeOffset(2026, 9, 10, 15, 0, 0, TimeSpan.Zero));

    public static CheckedOut CheckedOut(Guid bookingId, DateTimeOffset checkedOutAt, DateOnly? checkOut = null)
        => new(bookingId, 101, "ada@example.com", checkOut ?? new DateOnly(2026, 9, 12), checkedOutAt);

    public static readonly DateTimeOffset QuarterPastNineOnTheTwelfth = new(2026, 9, 12, 9, 15, 0, TimeSpan.Zero);
}
