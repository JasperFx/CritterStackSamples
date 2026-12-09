namespace HotelManagement.Infrastructure;

/// <summary>Every error the Event Model names, with its code and its sentence.</summary>
public static class Refusals
{
    public static readonly Refusal GuestAlreadyRegistered = new("guest-already-registered", "A guest cannot be registered more than once");

    public static readonly Refusal RoomAlreadyExists = new("room-already-exists", "A room with that number already exists");
    public static readonly Refusal RoomTypeReserved = new("room-type-reserved", "Any is reserved and cannot be a room type");
    public static readonly Refusal RoomNotFound = new("room-not-found", "No room with that number exists", 404);

    public static readonly Refusal GuestNotRegistered = new("guest-not-registered", "No guest is registered with that email");
    public static readonly Refusal InvalidStayDates = new("invalid-stay-dates", "Check-out must be after check-in");
    public static readonly Refusal StayInPast = new("stay-in-past", "Past nights can't be booked");
    public static readonly Refusal BookingWindowExceeded = new("booking-window-exceeded", "Bookings can be made up to 180 days ahead");
    public static readonly Refusal RoomUnavailable = new("room-unavailable", "Room is not available for the requested dates", 409);
    public static readonly Refusal CardDeclined = new("card-declined", "The card was declined", 402);
    public static readonly Refusal RoomTypeRequired = new("room-type-required", "Choose a room type, or Any");

    public static readonly Refusal RoomAlreadyClean = new("room-already-clean", "This room has nothing to clean");

    public static readonly Refusal BookingNotFound = new("booking-not-found", "No booking matches that id and email", 404);
    public static readonly Refusal AlreadyCheckedIn = new("already-checked-in", "This booking has already been checked in");
    public static readonly Refusal TooEarlyToCheckIn = new("too-early-to-check-in", "Check-in opens on the first day of the stay");
    public static readonly Refusal StayEnded = new("stay-ended", "This stay has already ended");
    public static readonly Refusal RoomNotReady = new("room-not-ready", "This room is still being cleaned");
    public static readonly Refusal NotCheckedIn = new("not-checked-in", "This booking has not been checked in");
    public static readonly Refusal AlreadyCheckedOut = new("already-checked-out", "This booking has already been checked out");

    public static readonly Refusal NotCheckedOut = new("not-checked-out", "This booking has not been checked out");
    public static readonly Refusal FolioNotSettled = new("folio-not-settled", "This folio has not been settled");
}
