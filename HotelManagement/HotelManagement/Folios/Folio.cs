using HotelManagement.Bookings;
using HotelManagement.Stays;

namespace HotelManagement.Folios;

// A booking's account: what the guest is charged and where settlement stands. A single-stream projection of the
// booking's stream (BookingId is a stream identity), and the to-do list of the Folio Settler and the Folio Mailer
public class Folio
{
    public const string Booked = "Booked";
    public const string CheckedInStatus = "Checked in";
    public const string CheckedOutStatus = "Checked out";
    public const string Settled = "Settled";
    public const string SettlementFailed = "Settlement failed";
    public const string Sent = "Sent";

    public Guid Id { get; set; }
    public GuestEmail Email { get; set; }
    public string GuestName { get; set; } = "";
    public RoomNumber RoomNumber { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public decimal NightlyRate { get; set; }
    public int NightsCharged { get; set; }
    public decimal TotalCharges { get; set; }
    public decimal HoldAmount { get; set; }
    public decimal CapturedAmount { get; set; }
    public decimal ChargedAmount { get; set; }
    public string Status { get; set; } = "";

    // Opened at the price of the booking
    public static Folio Create(RoomBooked e) => new()
    {
        Id = e.BookingId.Value, Email = e.Email, RoomNumber = e.RoomNumber, CheckIn = e.CheckIn, CheckOut = e.CheckOut,
        NightlyRate = e.NightlyRate, NightsCharged = e.CheckOut.DayNumber - e.CheckIn.DayNumber,
        TotalCharges = e.TotalCost, HoldAmount = e.HoldAmount, Status = Booked
    };

    public void Apply(CheckedIn e)
    {
        GuestName = e.GuestName;
        Status = CheckedInStatus;
    }

    public void Apply(CheckedOut _) => Status = CheckedOutStatus;

    // An early checkout charges fewer nights: the settled charges replace the booked ones
    public void Apply(FolioSettled e)
    {
        NightsCharged = e.NightsCharged;
        TotalCharges = e.TotalCharges;
        CapturedAmount = e.CapturedAmount;
        ChargedAmount = e.ChargedAmount;
        Status = Settled;
    }

    public void Apply(FolioSettlementFailed _) => Status = SettlementFailed;
    public void Apply(FolioSent _) => Status = Sent;
}
