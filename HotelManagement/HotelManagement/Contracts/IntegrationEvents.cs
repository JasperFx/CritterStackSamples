namespace HotelManagement.Contracts;

// What other systems hear over Kafka (Jeremy, round 7): versioned contracts of plain values, not the domain events.
// The card token and the authorization id never leave the hotel
// TODO: contract names (…V1), fields and topic names (Program.cs) are assumed; partner systems may want others

// A message about one booking: partitioned by its BookingId, so one booking's messages keep their order
// (Program.cs, one partitioning rule for every implementer)
public interface IBookingMessage
{
    Guid BookingId { get; }
}

public record GuestRegisteredV1(string Email, string Name, DateTimeOffset RegisteredAt);

public record RoomBookedV1(Guid BookingId, int RoomNumber, string Email, DateOnly CheckIn, DateOnly CheckOut,
    decimal TotalCost, DateTimeOffset BookedAt) : IBookingMessage;

public record GuestCheckedInV1(Guid BookingId, int RoomNumber, string Email, DateTimeOffset CheckedInAt) : IBookingMessage;

public record GuestCheckedOutV1(Guid BookingId, int RoomNumber, string Email, DateTimeOffset CheckedOutAt) : IBookingMessage;

public record FolioSettledV1(Guid BookingId, int NightsCharged, decimal TotalCharges, DateTimeOffset SettledAt) : IBookingMessage;
