using System.Security.Cryptography;
using System.Text;

namespace HotelManagement.Specs.Support;

// The shared Given vocabulary (Jeremy, round 9: one class per DCB tag). Parameter names are Howard's field names,
// so an example reads across; anything an example leaves out gets a plain default

public static class Ids
{
    // Howard's "bk-001" is a UUID in the model: the same text always gives the same booking id
    public static BookingId Booking(string name)
        => new(new Guid(MD5.HashData(Encoding.UTF8.GetBytes(name))));

    public static DateOnly D(string date) => DateOnly.Parse(date);
    public static DateTimeOffset T(string instant) => DateTimeOffset.Parse(instant);
}

public static class GuestHistory
{
    public static Registered Registered(string email = "guest@example.com", string name = "Ada Lovelace",
        DateTimeOffset? registeredAt = null)
        => new(new GuestEmail(email), name, registeredAt ?? new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));

    public static GuestLeftHotel Left(string email = "guest@example.com", DateTimeOffset? departedAt = null)
        => new(new GuestEmail(email), departedAt ?? new DateTimeOffset(2026, 9, 11, 9, 0, 0, TimeSpan.Zero));

    public static GuestArrivedAtHotel Arrived(string email = "guest@example.com", DateTimeOffset? arrivedAt = null)
        => new(new GuestEmail(email), arrivedAt ?? new DateTimeOffset(2026, 9, 11, 12, 0, 0, TimeSpan.Zero));
}

public static class RoomHistory
{
    public static RoomAdded Added(int roomNumber = 101, int floor = 1, string roomType = "Double", int capacity = 2,
        decimal nightlyRate = 180.00m)
        => new(new RoomNumber(roomNumber), floor, roomType, capacity, nightlyRate);

    public static AvailabilityRolled Rolled(int roomNumber = 101, string roomType = "Double", int capacity = 2,
        decimal nightlyRate = 180.00m, DateOnly? fromNight = null, DateOnly? throughNight = null, DateTimeOffset? rolledAt = null)
        => new(new RoomNumber(roomNumber), roomType, capacity, nightlyRate,
            fromNight ?? new DateOnly(2026, 10, 12), throughNight ?? new DateOnly(2027, 4, 10), rolledAt ?? new DateTimeOffset(2026, 10, 12, 0, 0, 0, TimeSpan.Zero));

    public static RoomReadied Readied(int roomNumber = 101, string cleanedBy = "Sam", DateTimeOffset? readiedAt = null)
        => new(new RoomNumber(roomNumber), cleanedBy, readiedAt ?? new DateTimeOffset(2026, 9, 12, 13, 0, 0, TimeSpan.Zero));
}

public static class WeekHistory
{
    public static BookingWindowExtended Extended(DateOnly weekOf, DateOnly? requiredThrough = null)
        => new(new BookingWeek(weekOf), requiredThrough ?? weekOf.AddDays(180));
}

public static class BookingHistory
{
    public static RoomBooked Booked(string? bookingId = null, int roomNumber = 101, string email = "guest@example.com",
        DateOnly? checkIn = null, DateOnly? checkOut = null, string cardToken = "tok-visa-4242",
        decimal nightlyRate = 180.00m, decimal? totalCost = null, decimal? holdAmount = null,
        string authorizationId = "auth-001", DateTimeOffset? bookedAt = null)
    {
        var @in = checkIn ?? new DateOnly(2026, 9, 10);
        var @out = checkOut ?? new DateOnly(2026, 9, 12);
        var total = totalCost ?? nightlyRate * (@out.DayNumber - @in.DayNumber);
        return new RoomBooked(Id(bookingId), new RoomNumber(roomNumber), new GuestEmail(email), @in, @out, cardToken,
            nightlyRate, total, holdAmount ?? Math.Round(total * 0.75m, 2, MidpointRounding.AwayFromZero),
            authorizationId, bookedAt ?? new DateTimeOffset(2026, 8, 1, 10, 0, 0, TimeSpan.Zero));
    }

    public static CheckedIn CheckedIn(string? bookingId = null, string email = "guest@example.com",
        string guestName = "Ada Lovelace", int roomNumber = 101, DateOnly? checkOut = null, DateTimeOffset? checkedInAt = null)
        => new(Id(bookingId), new GuestEmail(email), guestName, new RoomNumber(roomNumber),
            checkOut ?? new DateOnly(2026, 9, 12), checkedInAt ?? new DateTimeOffset(2026, 9, 10, 15, 0, 0, TimeSpan.Zero));

    public static CheckedOut CheckedOut(string? bookingId = null, int roomNumber = 101, string email = "guest@example.com",
        DateOnly? checkOut = null, DateTimeOffset? checkedOutAt = null)
        => new(Id(bookingId), new RoomNumber(roomNumber), new GuestEmail(email),
            checkOut ?? new DateOnly(2026, 9, 12), checkedOutAt ?? new DateTimeOffset(2026, 9, 12, 9, 15, 0, TimeSpan.Zero));

    public static FolioSettled Settled(string? bookingId = null, int nightsCharged = 2, decimal totalCharges = 360.00m,
        decimal capturedAmount = 270.00m, decimal chargedAmount = 90.00m, decimal releasedAmount = 0.00m, DateTimeOffset? settledAt = null)
        => new(Id(bookingId), nightsCharged, totalCharges, capturedAmount, chargedAmount, releasedAmount,
            settledAt ?? new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero));

    public static FolioSettlementFailed SettlementFailed(string? bookingId = null, decimal capturedAmount = 0.00m,
        string reason = "Card declined", DateTimeOffset? failedAt = null)
        => new(Id(bookingId), capturedAmount, reason, failedAt ?? new DateTimeOffset(2026, 9, 12, 10, 0, 0, TimeSpan.Zero));

    public static FolioSent Sent(string? bookingId = null, string email = "guest@example.com", string messageId = "msg-001",
        DateTimeOffset? sentAt = null)
        => new(Id(bookingId), new GuestEmail(email), messageId, sentAt ?? new DateTimeOffset(2026, 9, 12, 10, 5, 0, TimeSpan.Zero));

    // A booking Howard leaves unnamed is a booking of its own
    private static BookingId Id(string? bookingId) => bookingId is null ? BookingId.New() : Ids.Booking(bookingId);
}
